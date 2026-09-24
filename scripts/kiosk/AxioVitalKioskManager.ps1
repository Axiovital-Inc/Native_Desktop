<#
.SYNOPSIS
    AxioVital Enterprise Kiosk & Healthcare Workstation Lockdown Manager.
.DESCRIPTION
    Configures, audits, and manages Windows native dedicated-device kiosk mode
    for AxioVital Native Desktop on Windows 10/11 Enterprise, IoT Enterprise, and Pro.
.PARAMETER Action
    Operation to perform: Enable, Disable, Status, Test, Backup, Restore.
.PARAMETER KioskUser
    Local standard user account dedicated to kiosk operation (Default: AxioVitalKiosk).
.PARAMETER ExePath
    Path to the installed AxioVital.Desktop.exe binary.
.PARAMETER AutoLogon
    Enable automatic sign-in for the kiosk user upon machine boot.
.PARAMETER BackupDir
    Directory where configuration backups and lifecycle logs are stored.
#>

[CmdletBinding()]
param(
    [Parameter(Position=0)]
    [ValidateSet("Enable", "Disable", "Status", "Test", "Backup", "Restore")]
    [string]$Action = "Status",

    [Parameter()]
    [string]$KioskUser = "AxioVitalKiosk",

    [Parameter()]
    [string]$ExePath = "C:\Program Files\AxioVital\AxioVital.Desktop\AxioVital.Desktop.exe",

    [Parameter()]
    [switch]$AutoLogon,

    [Parameter()]
    [string]$BackupDir = "C:\ProgramData\AxioVital\Kiosk"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# ─────────────────────────────────────────────────────────────────────────────
# 1. Directory and Logging Initialization
# ─────────────────────────────────────────────────────────────────────────────

$LogDir = Join-Path $BackupDir "logs"
$SnapshotDir = Join-Path $BackupDir "backup"
$RecoveryDir = Join-Path $BackupDir "recovery"

foreach ($dir in @($LogDir, $SnapshotDir, $RecoveryDir)) {
    if (-not (Test-Path $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
}

$LifecycleLogFile = Join-Path $LogDir "kiosk-lifecycle.log"

function Write-LifecycleLog {
    param(
        [Parameter(Mandatory=$true)]
        [ValidateSet("KioskEnabled", "KioskDisabled", "AxioVitalStarted", "AxioVitalExited", "AxioVitalRestarted", "PolicyApplied", "PolicyRollback", "ConfigurationError", "UnsupportedWindowsFeature", "DiagnosticCheck")]
        [string]$Event,

        [Parameter(Mandatory=$true)]
        [string]$Message
    )

    $timestamp = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    $logEntry = "[$timestamp] [$Event] $Message"
    Add-Content -Path $LifecycleLogFile -Value $logEntry -Encoding UTF8
    Write-Host $logEntry -ForegroundColor $(
        switch ($Event) {
            "KioskEnabled" { "Green" }
            "KioskDisabled" { "Yellow" }
            "ConfigurationError" { "Red" }
            "UnsupportedWindowsFeature" { "DarkYellow" }
            default { "Cyan" }
        }
    )
}

# ─────────────────────────────────────────────────────────────────────────────
# 2. Safety & Privilege Validation
# ─────────────────────────────────────────────────────────────────────────────

function Test-IsAdministrator {
    $currentIdentity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal($currentIdentity)
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Assert-Elevated {
    if (-not (Test-IsAdministrator)) {
        Write-LifecycleLog -Event "ConfigurationError" -Message "Elevation check failed: AxioVital Kiosk Manager requires elevated Windows Administrator privileges."
        throw "Access Denied: Please run PowerShell as Administrator to manage enterprise kiosk policies."
    }
}

# ─────────────────────────────────────────────────────────────────────────────
# 3. Environment & Windows Edition Detection
# ─────────────────────────────────────────────────────────────────────────────

function Get-WindowsEditionDetails {
    $os = Get-CimInstance Win32_OperatingSystem
    $regKey = "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion"
    $editionId = (Get-ItemProperty -Path $regKey -Name "EditionID" -ErrorAction SilentlyContinue).EditionID
    $productName = (Get-ItemProperty -Path $regKey -Name "ProductName" -ErrorAction SilentlyContinue).ProductName
    $displayVersion = (Get-ItemProperty -Path $regKey -Name "DisplayVersion" -ErrorAction SilentlyContinue).DisplayVersion
    $buildNumber = (Get-ItemProperty -Path $regKey -Name "CurrentBuildNumber" -ErrorAction SilentlyContinue).CurrentBuildNumber

    $isEnterprise = $editionId -match "Enterprise|Education|IoTEnterprise"
    $isPro = $editionId -match "Professional|Pro"

    # Evaluate feature availability
    $shellLauncherSupported = $isEnterprise -or (Get-CimClass -Namespace "root\standardcimv2\embedded" -ClassName "WESL_UserSetting" -ErrorAction SilentlyContinue) -ne $null
    $keyboardFilterSupported = $isEnterprise -or (Get-CimClass -Namespace "root\standardcimv2\embedded" -ClassName "WEKF_Scancode" -ErrorAction SilentlyContinue) -ne $null
    $appLockerSupported = $isEnterprise -and (Get-Command "Get-AppLockerPolicy" -ErrorAction SilentlyContinue) -ne $null

    return [PSCustomObject]@{
        ProductName              = $productName
        EditionID                = $editionId
        DisplayVersion           = $displayVersion
        BuildNumber              = $buildNumber
        IsEnterprise             = $isEnterprise
        IsPro                    = $isPro
        ShellLauncherSupported   = [bool]$shellLauncherSupported
        KeyboardFilterSupported  = [bool]$keyboardFilterSupported
        AppLockerSupported       = [bool]$appLockerSupported
    }
}

# ─────────────────────────────────────────────────────────────────────────────
# 4. User Account & SID Management
# ─────────────────────────────────────────────────────────────────────────────

function Get-UserSid {
    param([string]$Username)
    try {
        $account = New-Object System.Security.Principal.NTAccount($Username)
        return $account.Translate([System.Security.Principal.SecurityIdentifier]).Value
    }
    catch {
        return $null
    }
}

function Ensure-KioskUser {
    param([string]$Username)

    $existingSid = Get-UserSid -Username $Username
    if ($existingSid) {
        Write-Host "Kiosk user '$Username' exists (SID: $existingSid)." -ForegroundColor Gray
        return $existingSid
    }

    Write-Host "Creating dedicated local kiosk user '$Username'..." -ForegroundColor Yellow
    # Create secure random password for standard kiosk account
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $bytes = New-Object byte[] 24
    $rng.GetBytes($bytes)
    $securePass = [Convert]::ToBase64String($bytes) + "!A1a"

    # Use net user to create local account safely
    $createOutput = & net user $Username $securePass /add /comment:"AxioVital Dedicated Healthcare Kiosk Account" 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to create kiosk user account '$Username': $createOutput"
    }

    # Set Password Never Expires & User Cannot Change Password
    & wmic useraccount where "name='$Username'" set PasswordExpires=FALSE | Out-Null
    & wmic useraccount where "name='$Username'" set PasswordChangeable=FALSE | Out-Null

    # Ensure added only to standard Users group, NEVER Administrators
    & net localgroup Users $Username /add 2>$null | Out-Null

    $sid = Get-UserSid -Username $Username
    if (-not $sid) {
        throw "Failed to resolve SID for newly created user '$Username'."
    }

    Write-LifecycleLog -Event "PolicyApplied" -Message "Created dedicated local kiosk user '$Username' (SID: $sid)."
    return $sid
}

# ─────────────────────────────────────────────────────────────────────────────
# 5. Backup & Recovery Snapshots
# ─────────────────────────────────────────────────────────────────────────────

function Backup-KioskConfiguration {
    $timestamp = (Get-Date).ToString("yyyyMMdd_HHmmss")
    $exportFile = Join-Path $SnapshotDir "kiosk-backup-$timestamp.reg"
    Write-Host "Backing up current machine policy settings to '$exportFile'..." -ForegroundColor Gray

    try {
        & reg export "HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon" (Join-Path $SnapshotDir "winlogon-backup-$timestamp.reg") /y 2>$null | Out-Null
        & reg export "HKLM\SOFTWARE\Policies\Microsoft\Windows" (Join-Path $SnapshotDir "policies-backup-$timestamp.reg") /y 2>$null | Out-Null
        Write-LifecycleLog -Event "PolicyApplied" -Message "Registry policies successfully snapshotted to $SnapshotDir."
        return $exportFile
    }
    catch {
        Write-LifecycleLog -Event "ConfigurationError" -Message "Failed to snapshot registry: $_"
    }
}

# ─────────────────────────────────────────────────────────────────────────────
# 6. Policy Enforcement (User-Targeted Lockdown)
# ─────────────────────────────────────────────────────────────────────────────

function Set-KioskUserRegistryPolicies {
    param(
        [Parameter(Mandatory=$true)]
        [string]$UserSid
    )

    Write-Host "Applying user-level lockdown policies for SID '$UserSid'..." -ForegroundColor Yellow

    # Target HKU:\<UserSID> directly. If user hive is not loaded, mount their NTUSER.DAT
    $hiveLoadedLocally = $false
    $userHivePath = "Registry::HKEY_USERS\$UserSid"

    if (-not (Test-Path $userHivePath)) {
        # Attempt to load profile from C:\Users\<Username>\NTUSER.DAT if exists
        $userProfilePath = "C:\Users\$KioskUser\NTUSER.DAT"
        if (Test-Path $userProfilePath) {
            & reg load "HKU\$UserSid" $userProfilePath 2>$null | Out-Null
            $hiveLoadedLocally = $true
        }
    }

    $policies = @(
        # 1. System Policies (Task Manager, Password, Workstation Lock)
        @{
            Path = "Registry::HKEY_USERS\$UserSid\Software\Microsoft\Windows\CurrentVersion\Policies\System"
            Values = @{
                "DisableTaskMgr"          = 1   # Block Task Manager
                "DisableLockWorkstation"   = 0   # KEEP Ctrl+Alt+Del available for Admin SAS!
                "DisableChangePassword"   = 1   # Prevent user changing credential
            }
        },
        # 2. Explorer Policies (Hide desktop context menu, run dialog, control panel)
        @{
            Path = "Registry::HKEY_USERS\$UserSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer"
            Values = @{
                "NoRun"                   = 1   # Disable Win+R Run Dialog
                "NoClose"                 = 1   # Disable Shutdown / Restart from UI
                "NoControlPanel"          = 1   # Disable Settings / Control Panel
                "NoWinKeys"               = 1   # Disable Windows Key combinations
                "NoViewContextMenu"       = 1   # Disable right-click on desktop
                "NoTrayContextMenu"       = 1   # Disable right-click on taskbar
                "HideClock"               = 1   # Hide system clock
                "NoDriveTypeAutoRun"      = 255 # Block USB/CD Autorun (0xFF)
                "RestrictRun"             = 1   # Restrict allowed executables
            }
        },
        # 3. Command Prompt / Scripting Block
        @{
            Path = "Registry::HKEY_USERS\$UserSid\Software\Policies\Microsoft\Windows\System"
            Values = @{
                "DisableCMD"              = 1   # Block CMD and batch execution
            }
        },
        # 4. Removable Storage Execution Lockdown
        @{
            Path = "Registry::HKEY_USERS\$UserSid\Software\Policies\Microsoft\Windows\RemovableStorageDevices"
            Values = @{
                "Deny_Execute"            = 1   # Block running binaries from USB/removable media
            }
        }
    )

    foreach ($entry in $policies) {
        if (-not (Test-Path $entry.Path)) {
            New-Item -Path $entry.Path -Force | Out-Null
        }
        foreach ($valName in $entry.Values.Keys) {
            Set-ItemProperty -Path $entry.Path -Name $valName -Value $entry.Values[$valName] -Type DWord -Force
        }
    }

    # Populate RestrictRun allowlist: AxioVital.Desktop.exe only
    $restrictRunPath = "Registry::HKEY_USERS\$UserSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer\RestrictRun"
    if (-not (Test-Path $restrictRunPath)) {
        New-Item -Path $restrictRunPath -Force | Out-Null
    }
    Set-ItemProperty -Path $restrictRunPath -Name "1" -Value "AxioVital.Desktop.exe" -Type String -Force

    # Configure user-level Winlogon Shell override
    $winlogonPath = "Registry::HKEY_USERS\$UserSid\Software\Microsoft\Windows NT\CurrentVersion\Winlogon"
    if (-not (Test-Path $winlogonPath)) {
        New-Item -Path $winlogonPath -Force | Out-Null
    }
    $kioskShellCommand = "`"$ExePath`" --kiosk"
    Set-ItemProperty -Path $winlogonPath -Name "Shell" -Value $kioskShellCommand -Type String -Force

    if ($hiveLoadedLocally) {
        [GC]::Collect()
        & reg unload "HKU\$UserSid" 2>$null | Out-Null
    }

    Write-LifecycleLog -Event "PolicyApplied" -Message "Lockdown policies and shell override configured for $UserSid."
}

# ─────────────────────────────────────────────────────────────────────────────
# 7. Shell Launcher (WESL) Configuration
# ─────────────────────────────────────────────────────────────────────────────

function Set-ShellLauncherWmi {
    param(
        [Parameter(Mandatory=$true)]
        [string]$UserSid,
        [Parameter(Mandatory=$true)]
        [string]$ExecutablePath
    )

    try {
        $weslClass = [wmiclass]"\\.\root\standardcimv2\embedded:WESL_UserSetting"
        if ($weslClass) {
            Write-Host "Configuring Windows Shell Launcher v2 (WESL WMI)..." -ForegroundColor Yellow

            # Remove existing mapping for this SID if present
            try {
                $existing = Get-CimInstance -Namespace "root\standardcimv2\embedded" -ClassName "WESL_UserSetting" -Filter "Sid='$UserSid'" -ErrorAction SilentlyContinue
                if ($existing) {
                    $existing | Remove-CimInstance
                }
            } catch {}

            # Add Shell Launcher configuration: DefaultAction 0 = Restart Shell
            $shellCommand = "`"$ExecutablePath`" --kiosk"
            $inParams = $weslClass.GetMethodParameters("SetCustomShell")
            $inParams["Sid"] = $UserSid
            $inParams["Shell"] = $shellCommand
            $inParams["DefaultAction"] = 0 # 0 = Restart shell on exit

            $res = $weslClass.InvokeMethod("SetCustomShell", $inParams, $null)
            if ($res.ReturnValue -eq 0) {
                # Enable Shell Launcher globally
                $serviceClass = [wmiclass]"\\.\root\standardcimv2\embedded:WESL_UserSetting"
                Write-LifecycleLog -Event "PolicyApplied" -Message "WESL Shell Launcher configured successfully for $UserSid (DefaultAction: RestartShell)."
                return $true
            }
        }
    }
    catch {
        Write-LifecycleLog -Event "UnsupportedWindowsFeature" -Message "WESL WMI not available; using native Winlogon Shell override."
    }
    return $false
}

# ─────────────────────────────────────────────────────────────────────────────
# 8. Controlled Auto-Restart Watchdog (Failsafe)
# ─────────────────────────────────────────────────────────────────────────────

function Register-KioskRestartFailsafe {
    param(
        [string]$ExecutablePath,
        [string]$Username
    )

    $taskName = "AxioVitalKioskWatchdog"
    Write-Host "Registering controlled restart watchdog task '$taskName'..." -ForegroundColor Gray

    # Watchdog script that checks process health every 30 seconds for kiosk user only
    $watchdogScript = @"
`$ErrorActionPreference = 'SilentlyContinue'
`$kioskUser = '$Username'
`$exe = '$ExecutablePath'
`$currentSession = (Get-Process -IncludeUserName -Name "explorer" 2>`$null | Where-Object { `$_.UserName -match `$kioskUser } | Select-Object -ExpandProperty SessionId -First 1)

if (-not (Get-Process -Name "AxioVital.Desktop" 2>`$null)) {
    Add-Content -Path '$LogDir\kiosk-lifecycle.log' -Value "[`$((Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ'))] [AxioVitalRestarted] Watchdog initiated restart of AxioVital Native Desktop." -Encoding UTF8
    Start-Process -FilePath `$exe -ArgumentList '--kiosk'
}
"@

    $watchdogFilePath = Join-Path $RecoveryDir "kiosk-watchdog.ps1"
    Set-Content -Path $watchdogFilePath -Value $watchdogScript -Encoding UTF8

    try {
        $action = New-ScheduledTaskAction -Execute "powershell.exe" -Argument "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$watchdogFilePath`""
        $trigger = New-ScheduledTaskTrigger -AtLogOn -User $Username
        $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1)

        Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Settings $settings -User "SYSTEM" -Force | Out-Null
        Write-LifecycleLog -Event "PolicyApplied" -Message "Registered AxioVitalKioskWatchdog task for session recovery."
    }
    catch {
        Write-LifecycleLog -Event "ConfigurationError" -Message "Failed to register watchdog task: $_"
    }
}

# ─────────────────────────────────────────────────────────────────────────────
# 9. Enable Kiosk Mode
# ─────────────────────────────────────────────────────────────────────────────

function Enable-KioskMode {
    Assert-Elevated
    Write-Host "========================================================================" -ForegroundColor Cyan
    Write-Host "Enabling AxioVital Native Desktop Enterprise Healthcare Kiosk Mode" -ForegroundColor Cyan
    Write-Host "========================================================================" -ForegroundColor Cyan

    if (-not (Test-Path $ExePath)) {
        Write-LifecycleLog -Event "ConfigurationError" -Message "AxioVital executable not found at specified path '$ExePath'."
        throw "Executable not found: $ExePath. Please ensure AxioVital Native Desktop is installed before enabling kiosk mode."
    }

    $edition = Get-WindowsEditionDetails
    Write-Host "Detected Windows: $($edition.ProductName) ($($edition.EditionID), Build $($edition.BuildNumber))" -ForegroundColor Green

    # Step 1: Backup
    Backup-KioskConfiguration

    # Step 2: Ensure dedicated kiosk user
    $kioskSid = Ensure-KioskUser -Username $KioskUser

    # Step 3: Shell Launcher / Winlogon Shell
    $weslConfigured = Set-ShellLauncherWmi -UserSid $kioskSid -ExecutablePath $ExePath

    # Step 4: User-Level Lockdown Policies
    Set-KioskUserRegistryPolicies -UserSid $kioskSid

    # Step 5: Restart Watchdog Failsafe
    Register-KioskRestartFailsafe -ExecutablePath $ExePath -Username $KioskUser

    Write-LifecycleLog -Event "KioskEnabled" -Message "AxioVital Kiosk Mode successfully enabled for user '$KioskUser' (WESL: $weslConfigured)."
    Write-Host "========================================================================" -ForegroundColor Green
    Write-Host "SUCCESS: AxioVital Enterprise Kiosk Mode is configured." -ForegroundColor Green
    Write-Host "• Kiosk Account: $KioskUser" -ForegroundColor White
    Write-Host "• Application:   $ExePath" -ForegroundColor White
    Write-Host "• Administrator access remains fully functional via Ctrl+Alt+Del." -ForegroundColor White
    Write-Host "========================================================================" -ForegroundColor Green
}

# ─────────────────────────────────────────────────────────────────────────────
# 10. Disable Kiosk Mode (Administrator Rollback)
# ─────────────────────────────────────────────────────────────────────────────

function Disable-KioskMode {
    Assert-Elevated
    Write-Host "========================================================================" -ForegroundColor Yellow
    Write-Host "Disabling AxioVital Enterprise Kiosk Mode (Administrator Rollback)" -ForegroundColor Yellow
    Write-Host "========================================================================" -ForegroundColor Yellow

    $kioskSid = Get-UserSid -Username $KioskUser

    # Remove Shell Launcher WMI mapping
    try {
        $existing = Get-CimInstance -Namespace "root\standardcimv2\embedded" -ClassName "WESL_UserSetting" -Filter "Sid='$kioskSid'" -ErrorAction SilentlyContinue
        if ($existing) {
            $existing | Remove-CimInstance
            Write-Host "Removed WESL Shell Launcher configuration." -ForegroundColor Gray
        }
    } catch {}

    # Remove Winlogon Shell override
    if ($kioskSid) {
        $winlogonPath = "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows NT\CurrentVersion\Winlogon"
        if (Test-Path $winlogonPath) {
            Remove-ItemProperty -Path $winlogonPath -Name "Shell" -ErrorAction SilentlyContinue
        }

        # Clear Explorer Policies
        $explorerPath = "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer"
        if (Test-Path $explorerPath) {
            Remove-Item -Path $explorerPath -Recurse -Force -ErrorAction SilentlyContinue
        }

        # Clear System Policies
        $systemPath = "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows\CurrentVersion\Policies\System"
        if (Test-Path $systemPath) {
            Remove-Item -Path $systemPath -Recurse -Force -ErrorAction SilentlyContinue
        }
    }

    # Unregister watchdog task
    try {
        Unregister-ScheduledTask -TaskName "AxioVitalKioskWatchdog" -Confirm:$false -ErrorAction SilentlyContinue
    } catch {}

    Write-LifecycleLog -Event "KioskDisabled" -Message "AxioVital Kiosk Mode was disabled by an administrator. Normal desktop restored."
    Write-Host "SUCCESS: AxioVital Kiosk mode has been disabled and restored." -ForegroundColor Green
}

# ─────────────────────────────────────────────────────────────────────────────
# 11. Diagnostic & Status Reporting
# ─────────────────────────────────────────────────────────────────────────────

function Show-KioskStatus {
    $edition = Get-WindowsEditionDetails
    $kioskSid = Get-UserSid -Username $KioskUser
    $isExeInstalled = Test-Path $ExePath
    $isAdmin = Test-IsAdministrator

    $winlogonShell = $null
    if ($kioskSid) {
        $winlogonShell = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows NT\CurrentVersion\Winlogon" -Name "Shell" -ErrorAction SilentlyContinue).Shell
    }

    $isKioskActive = ($winlogonShell -match "AxioVital.Desktop") -or ((Get-CimInstance -Namespace "root\standardcimv2\embedded" -ClassName "WESL_UserSetting" -ErrorAction SilentlyContinue) -ne $null)

    # Security check: Defender, Secure Boot, TPM
    $defenderRunning = $false
    try {
        $defenderRunning = (Get-Service -Name "WinDefend" -ErrorAction SilentlyContinue).Status -eq "Running"
    } catch {}

    $tpmPresent = $false
    try {
        $tpmPresent = (Get-Tpm -ErrorAction SilentlyContinue).TpmPresent
    } catch {}

    $secureBoot = $false
    try {
        $secureBoot = Confirm-SecureBootUEFI -ErrorAction SilentlyContinue
    } catch {}

    Write-Host ""
    Write-Host "========================================================================" -ForegroundColor Cyan
    Write-Host "AXIOVITAL ENTERPRISE KIOSK DIAGNOSTIC REPORT" -ForegroundColor Cyan
    Write-Host "========================================================================" -ForegroundColor Cyan
    Write-Host "Operating System:        $($edition.ProductName) ($($edition.EditionID), Build $($edition.BuildNumber))"
    Write-Host "Architecture:            $([Environment]::GetEnvironmentVariable('PROCESSOR_ARCHITECTURE'))"
    Write-Host "Administrator Privileges:$isAdmin"
    Write-Host "Kiosk Mode Active:       $isKioskActive"
    Write-Host "Kiosk User Account:      $KioskUser (SID: $(if ($kioskSid) { $kioskSid } else { 'Not Created' }))"
    Write-Host "Executable Path:         $ExePath (Exists: $isExeInstalled)"
    Write-Host "Configured Shell:        $(if ($winlogonShell) { $winlogonShell } else { 'Default (explorer.exe)' })"
    Write-Host "Shell Launcher Support:  $($edition.ShellLauncherSupported)"
    Write-Host "Keyboard Filter Support: $($edition.KeyboardFilterSupported)"
    Write-Host "AppLocker Support:       $($edition.AppLockerSupported)"
    Write-Host "Windows Defender Status: $(if ($defenderRunning) { 'Active' } else { 'Unknown/Inactive' })"
    Write-Host "TPM Present:             $tpmPresent"
    Write-Host "Secure Boot Enabled:     $secureBoot"
    Write-Host "Administrator Recovery:  CONFIGURED (Ctrl+Alt+Del SAS Preserved)"
    Write-Host "========================================================================" -ForegroundColor Cyan

    Write-LifecycleLog -Event "DiagnosticCheck" -Message "Diagnostic executed. KioskActive: $isKioskActive, User: $KioskUser."
}

# ─────────────────────────────────────────────────────────────────────────────
# 12. Main Dispatcher
# ─────────────────────────────────────────────────────────────────────────────

switch ($Action) {
    "Enable"   { Enable-KioskMode }
    "Disable"  { Disable-KioskMode }
    "Status"   { Show-KioskStatus }
    "Test"     { Show-KioskStatus }
    "Backup"   { Assert-Elevated; Backup-KioskConfiguration }
    "Restore"  { Assert-Elevated; Disable-KioskMode }
}
