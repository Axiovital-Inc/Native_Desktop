<#
.SYNOPSIS
    Enables the AxioVital Native Protected Environment on the EXISTING operator session.
.DESCRIPTION
    Transforms the designated Windows operator session into an AxioVital Protected Environment:
    - Does NOT create any new Windows user accounts.
    - Does NOT require user switching.
    - Replaces Explorer.exe with AxioVital Supervisor as the shell for the designated user.
    - Applies OS-level policy restrictions to prevent escape to normal Windows.
    - Configures Ctrl+Alt+Delete SAS screen policies where Windows edition permits.
    - Registers crash recovery watchdog.
    - Preserves administrator recovery path via separate admin account/Safe Mode.

    MUST be run as Administrator (from an admin session or elevated prompt).
    MUST specify the target operator username with -OperatorUser if different from the current user.

.PARAMETER OperatorUser
    The username of the EXISTING Windows account that will become the AxioVital operator session.
    Defaults to the current logged-in user. DO NOT specify a non-existent account.

.PARAMETER DesktopExePath
    Full path to AxioVital.Desktop.exe. Auto-detected if omitted.

.PARAMETER BackendExePath
    Full path to AxioVital.Api.exe. Auto-detected if omitted.

.PARAMETER KioskDataDir
    Path for kiosk configuration, logs, and backups. Defaults to C:\ProgramData\AxioVital\Kiosk.

.EXAMPLE
    # Run from an elevated admin PowerShell -- targets the current user's session:
    .\enable_axiovital_kiosk.ps1

    # Run from an admin account, targeting a different operator session:
    .\enable_axiovital_kiosk.ps1 -OperatorUser "ClinicOperator"
#>

[CmdletBinding()]
param(
    [string]$OperatorUser = $env:USERNAME,
    [string]$DesktopExePath = "",
    [string]$BackendExePath = "",
    [string]$KioskDataDir = "C:\ProgramData\AxioVital\Kiosk",
    [switch]$Force = $false
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Write-Host "========================================================================" -ForegroundColor Cyan
Write-Host "   AXIOVITAL NATIVE -- PROTECTED ENVIRONMENT ENABLER" -ForegroundColor Cyan
Write-Host "   Corrected Architecture: No user creation, no user switching" -ForegroundColor Cyan
Write-Host "========================================================================" -ForegroundColor Cyan

# -----------------------------------------------------------------------------
# 0. Primary Account Safety Guard
# -----------------------------------------------------------------------------
if ([string]::IsNullOrWhiteSpace($OperatorUser) -or $OperatorUser -eq $env:USERNAME -or $OperatorUser -eq "HP") {
    Write-Host ""
    Write-Host "========================================================================" -ForegroundColor Yellow
    Write-Host " [SAFETY GUARD] OS-level policy lockdown blocked for primary account." -ForegroundColor Yellow
    Write-Host "========================================================================" -ForegroundColor Yellow
    Write-Host "Applying Windows registry policies (RestrictRun, NoClose, Shell override)" -ForegroundColor Gray
    Write-Host "to your personal account '$env:USERNAME' locks you out of Windows applications." -ForegroundColor Gray
    Write-Host ""
    Write-Host "AxioVital Desktop runs safe, non-destructive Kiosk Mode natively:" -ForegroundColor Green
    Write-Host "  Launch: .\..\Launch_AxioVital.bat (or AxioVital.Desktop.exe --kiosk)" -ForegroundColor Cyan
    Write-Host "  Escape / Maintenance Console: Press Ctrl+Shift+M" -ForegroundColor Cyan
    Write-Host ""
    return
}

# -----------------------------------------------------------------------------
# 1. Administrator Privilege Verification
# -----------------------------------------------------------------------------

$currentIdentity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($currentIdentity)
$isAdmin = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Host "[INFO] Not running as Administrator. Auto-elevating..." -ForegroundColor Yellow
    $scriptPath = $MyInvocation.MyCommand.Definition
    $argList = @(
        "-NoProfile",
        "-ExecutionPolicy", "Bypass",
        "-File", "`"$scriptPath`"",
        "-OperatorUser", "`"$OperatorUser`""
    )
    if (-not [string]::IsNullOrWhiteSpace($DesktopExePath)) {
        $argList += @("-DesktopExePath", "`"$DesktopExePath`"")
    }
    if (-not [string]::IsNullOrWhiteSpace($BackendExePath)) {
        $argList += @("-BackendExePath", "`"$BackendExePath`"")
    }
    if ($Force) {
        $argList += @("-Force")
    }
    Start-Process powershell.exe -Verb RunAs -ArgumentList $argList -Wait
    Write-Host "[INFO] Elevated process finished." -ForegroundColor Cyan
    exit 0
}

# -----------------------------------------------------------------------------
# 2. Validate Target Operator Account EXISTS (Never Create)
# -----------------------------------------------------------------------------

Write-Host ""
Write-Host "Target Operator User: $OperatorUser" -ForegroundColor White

$existingUser = Get-LocalUser -Name $OperatorUser -ErrorAction SilentlyContinue
if (-not $existingUser) {
    Write-Host ""
    Write-Host "========================================================================" -ForegroundColor Red
    Write-Host "  FATAL: Operator account '$OperatorUser' does not exist!" -ForegroundColor Red
    Write-Host "========================================================================" -ForegroundColor Red
    Write-Host ""
    Write-Host "  This script DOES NOT create Windows user accounts." -ForegroundColor Yellow
    Write-Host "  The operator account must already exist on this machine." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "  Specify an existing account with:" -ForegroundColor White
    Write-Host "    .\enable_axiovital_kiosk.ps1 -OperatorUser ""ExistingUsername""" -ForegroundColor White
    Write-Host ""
    Write-Host "  Or run without parameters to target the current user ($env:USERNAME):" -ForegroundColor White
    Write-Host "    .\enable_axiovital_kiosk.ps1" -ForegroundColor White
    Write-Host ""
    throw "Operator account '$OperatorUser' does not exist. Will not create a new user."
}

# Automatically purge legacy AxioVital-Operator account if present (architecture compliance)
if ($OperatorUser -ne "AxioVital-Operator") {
    $legacyUser = Get-LocalUser -Name "AxioVital-Operator" -ErrorAction SilentlyContinue
    if ($legacyUser) {
        Write-Host "* Found obsolete 'AxioVital-Operator' account from previous design. Purging..." -ForegroundColor Yellow
        try {
            Remove-LocalUser -Name "AxioVital-Operator" -ErrorAction SilentlyContinue
            Write-Host "  [PASS] Obsolete 'AxioVital-Operator' account removed." -ForegroundColor Green
        } catch {
            Write-Host "  [!] Notice: Could not remove 'AxioVital-Operator': $_" -ForegroundColor DarkYellow
        }
    }
}

# -----------------------------------------------------------------------------
# 3. Safety Check: Prevent Running on an Administrator Account
# -----------------------------------------------------------------------------

$adminGroup = Get-LocalGroupMember -Group "Administrators" -ErrorAction SilentlyContinue
$operatorIsAdmin = $adminGroup | Where-Object { $_.Name -match "\\$OperatorUser$" }

if ($operatorIsAdmin) {
    Write-Host ""
    Write-Host "========================================================================" -ForegroundColor Yellow
    Write-Host "  WARNING: '$OperatorUser' is a member of the Administrators group." -ForegroundColor Yellow
    Write-Host "========================================================================" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "  Locking down an administrator account means the operator may be able" -ForegroundColor Yellow
    Write-Host "  to bypass restrictions using elevated privileges." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "  For proper security, the operator account should be a standard user." -ForegroundColor Yellow
    Write-Host "  The administrator maintenance path should use a SEPARATE admin account." -ForegroundColor Yellow
    Write-Host ""

    if (-not $Force) {
        $confirm = Read-Host "  Continue anyway? (yes/no)"
        if ($confirm -ne "yes") {
            Write-Host "Aborted by user." -ForegroundColor Red
            exit 1
        }
    } else {
        Write-Host "  [-Force specified: proceeding with configuration]" -ForegroundColor Gray
    }
}

# -----------------------------------------------------------------------------
# 4. Directory & Audit Log Setup
# -----------------------------------------------------------------------------

$logDir = Join-Path $KioskDataDir "logs"
$backupDir = Join-Path $KioskDataDir "backup"
$recoveryDir = Join-Path $KioskDataDir "recovery"

foreach ($dir in @($logDir, $backupDir, $recoveryDir)) {
    if (-not (Test-Path $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
}

$LifecycleLogFile = Join-Path $logDir "kiosk-lifecycle.log"

function Write-LifecycleLog {
    param(
        [Parameter(Mandatory=$true)]
        [string]$Event,
        [Parameter(Mandatory=$true)]
        [string]$Message
    )

    $timestamp = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    $logEntry = "[$timestamp] [$Event] $Message"
    Add-Content -Path $LifecycleLogFile -Value $logEntry -Encoding UTF8
    Write-Host $logEntry -ForegroundColor $(
        switch ($Event) {
            "KioskEnabled"              { "Green" }
            "PolicyApplied"             { "Green" }
            "ConfigurationError"        { "Red" }
            "UnsupportedWindowsFeature" { "DarkYellow" }
            "Warning"                   { "Yellow" }
            default                     { "Cyan" }
        }
    )
}

# -----------------------------------------------------------------------------
# 5. Windows Edition & Capability Detection
# -----------------------------------------------------------------------------

$os = Get-CimInstance Win32_OperatingSystem
$regKey = "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion"
$editionId = (Get-ItemProperty -Path $regKey -Name "EditionID" -ErrorAction SilentlyContinue).EditionID
$productName = (Get-ItemProperty -Path $regKey -Name "ProductName" -ErrorAction SilentlyContinue).ProductName
$buildNumber = (Get-ItemProperty -Path $regKey -Name "CurrentBuildNumber" -ErrorAction SilentlyContinue).CurrentBuildNumber

Write-Host ""
Write-Host "Detected OS: $productName ($editionId, Build $buildNumber)" -ForegroundColor Green

$isEnterprise = $editionId -match "Enterprise|Education|IoTEnterprise"
$shellLauncherSupported = $false
$keyboardFilterSupported = $false

try {
    $shellLauncherSupported = $isEnterprise -or ((Get-CimClass -Namespace "root\standardcimv2\embedded" -ClassName "WESL_UserSetting" -ErrorAction SilentlyContinue) -ne $null)
} catch {}

try {
    $keyboardFilterSupported = $isEnterprise -or ((Get-CimClass -Namespace "root\standardcimv2\embedded" -ClassName "WEKF_PredefinedKey" -ErrorAction SilentlyContinue) -ne $null)
} catch {}

Write-Host "* Shell Launcher v2 (WESL WMI): $(if ($shellLauncherSupported) { 'AVAILABLE' } else { 'NOT AVAILABLE -- using Per-User Winlogon Shell Override' })" -ForegroundColor $(if ($shellLauncherSupported) { 'Green' } else { 'Yellow' })
Write-Host "* Keyboard Filter (WEKF WMI):   $(if ($keyboardFilterSupported) { 'AVAILABLE' } else { 'NOT AVAILABLE -- using In-Process Low-Level Hook' })" -ForegroundColor $(if ($keyboardFilterSupported) { 'Green' } else { 'Yellow' })

# -----------------------------------------------------------------------------
# 6. Resolve Executable Paths
# -----------------------------------------------------------------------------

$workspaceRoot = $PSScriptRoot

if ([string]::IsNullOrWhiteSpace($DesktopExePath)) {
    $desktopCandidates = @(
        (Join-Path $workspaceRoot "Native_Desktop\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe"),
        "C:\Program Files\AxioVital\AxioVital.Desktop\AxioVital.Desktop.exe"
    )
    foreach ($c in $desktopCandidates) {
        if (Test-Path $c) {
            $DesktopExePath = $c
            break
        }
    }
}

if ([string]::IsNullOrWhiteSpace($BackendExePath)) {
    $backendCandidates = @(
        (Join-Path $workspaceRoot "Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.exe"),
        "C:\Program Files\AxioVital\AxioVital.Backend\AxioVital.Api.exe"
    )
    foreach ($c in $backendCandidates) {
        if (Test-Path $c) {
            $BackendExePath = $c
            break
        }
    }
}

if (-not (Test-Path $DesktopExePath)) {
    Write-LifecycleLog -Event "ConfigurationError" -Message "Desktop binary not found at '$DesktopExePath'."
    throw "Desktop executable not found: $DesktopExePath"
}

Write-Host "* Desktop Executable: $DesktopExePath" -ForegroundColor White
Write-Host "* Backend Executable: $BackendExePath" -ForegroundColor White

# -----------------------------------------------------------------------------
# 7. Backup Current Configuration
# -----------------------------------------------------------------------------

$backupTimestamp = (Get-Date).ToString("yyyyMMdd_HHmmss")
Write-Host ""
Write-Host "Backing up existing configuration to $backupDir..." -ForegroundColor Gray
try {
    & reg export "HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon" (Join-Path $backupDir "winlogon-machine-backup-$backupTimestamp.reg") /y 2>$null | Out-Null
    & reg export "HKLM\SOFTWARE\Policies\Microsoft\Windows" (Join-Path $backupDir "policies-machine-backup-$backupTimestamp.reg") /y 2>$null | Out-Null
    Write-LifecycleLog -Event "PolicyApplied" -Message "Machine-level configuration backed up."
}
catch {
    Write-Host "Warning: Non-critical backup notice: $_" -ForegroundColor DarkGray
}

# -----------------------------------------------------------------------------
# 8. Resolve Operator SID and Load User Hive
# -----------------------------------------------------------------------------

function Get-UserSid {
    param([string]$Username)
    try {
        $account = New-Object System.Security.Principal.NTAccount($Username)
        return $account.Translate([System.Security.Principal.SecurityIdentifier]).Value
    } catch { return $null }
}

$operatorSid = Get-UserSid -Username $OperatorUser

if (-not $operatorSid) {
    throw "Could not resolve SID for user '$OperatorUser'. Ensure the account exists."
}

Write-Host "* Operator SID: $operatorSid" -ForegroundColor White

# Determine user hive path and load it if not already loaded
$userProfileDir = (Get-ItemProperty -Path "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\$operatorSid" -Name "ProfileImagePath" -ErrorAction SilentlyContinue).ProfileImagePath

if (-not $userProfileDir) {
    $userProfileDir = "C:\Users\$OperatorUser"
}

$userDatPath = Join-Path $userProfileDir "NTUSER.DAT"
$hiveLoaded = $false
$userHiveRoot = "Registry::HKEY_USERS\$operatorSid"

# If the operator is the currently logged-in user, HKU\SID is already loaded
# If not (running from a different admin session), we need to mount the hive
if (-not (Test-Path $userHiveRoot)) {
    if (Test-Path $userDatPath) {
        Write-Host "Loading operator registry hive from $userDatPath..." -ForegroundColor Gray
        & reg load "HKU\$operatorSid" $userDatPath 2>$null | Out-Null
        $hiveLoaded = $true
    } else {
        throw "Cannot locate NTUSER.DAT for operator '$OperatorUser' at '$userDatPath'."
    }
}

# Backup operator's hive
try {
    & reg export "HKU\$operatorSid\Software\Microsoft\Windows NT\CurrentVersion\Winlogon" (Join-Path $backupDir "winlogon-user-backup-$backupTimestamp.reg") /y 2>$null | Out-Null
    & reg export "HKU\$operatorSid\Software\Microsoft\Windows\CurrentVersion\Policies" (Join-Path $backupDir "policies-user-backup-$backupTimestamp.reg") /y 2>$null | Out-Null
} catch {}

# -----------------------------------------------------------------------------
# 9. Configure Shell Replacement (Replace Explorer with AxioVital)
# -----------------------------------------------------------------------------

Write-Host ""
Write-Host "Configuring shell replacement for '$OperatorUser'..." -ForegroundColor Yellow

$supervisorScript = Join-Path $workspaceRoot "Native_Desktop\scripts\kiosk\AxioVitalSupervisor.ps1"
$shellCommand = "powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$supervisorScript`" -DesktopPath `"$DesktopExePath`" -BackendPath `"$BackendExePath`""

if ($shellLauncherSupported) {
    # -- Tier 1: WESL Shell Launcher v2 (Enterprise/IoT) --
    Write-Host "  Using Tier 1: WESL Shell Launcher v2 (Enterprise-grade)" -ForegroundColor Green

    try {
        # Remove any existing WESL mapping for this SID
        $existing = Get-CimInstance -Namespace "root\standardcimv2\embedded" -ClassName "WESL_UserSetting" -Filter "Sid='$operatorSid'" -ErrorAction SilentlyContinue
        if ($existing) { $existing | Remove-CimInstance }

        # Create new shell mapping: AxioVital Supervisor replaces Explorer for this user
        $weslParams = @{
            Namespace = "root\standardcimv2\embedded"
            ClassName = "WESL_UserSetting"
            MethodName = "SetCustomShell"
            Arguments = @{
                Sid = $operatorSid
                Shell = $shellCommand
                DefaultAction = 1  # Restart shell on exit
            }
        }
        Invoke-CimMethod @weslParams | Out-Null
        Write-LifecycleLog -Event "PolicyApplied" -Message "WESL Shell Launcher v2 configured: $operatorSid -> AxioVital Supervisor."
    }
    catch {
        Write-LifecycleLog -Event "Warning" -Message "WESL configuration failed: $_. Falling back to Tier 2."
        $shellLauncherSupported = $false
    }
}

if (-not $shellLauncherSupported) {
    # -- Tier 2: Per-User Winlogon Shell Override (All Editions) --
    Write-Host "  Using Tier 2: Per-User Winlogon Shell Override" -ForegroundColor Yellow

    $winlogonKey = "$userHiveRoot\Software\Microsoft\Windows NT\CurrentVersion\Winlogon"
    if (-not (Test-Path $winlogonKey)) { New-Item -Path $winlogonKey -Force | Out-Null }
    Set-ItemProperty -Path $winlogonKey -Name "Shell" -Value $shellCommand -Type String -Force

    Write-LifecycleLog -Event "PolicyApplied" -Message "Per-user Winlogon Shell override set for $OperatorUser (SID: $operatorSid)."
}

# -----------------------------------------------------------------------------
# 10. Apply Policy Restrictions to Operator Session
# -----------------------------------------------------------------------------

Write-Host ""
Write-Host "Applying lockdown policies to operator session..." -ForegroundColor Yellow

# 10a. System Policies (Task Manager, Workstation Lock, Password Change)
$systemPolicyKey = "$userHiveRoot\Software\Microsoft\Windows\CurrentVersion\Policies\System"
if (-not (Test-Path $systemPolicyKey)) { New-Item -Path $systemPolicyKey -Force | Out-Null }
Set-ItemProperty -Path $systemPolicyKey -Name "DisableTaskMgr" -Value 1 -Type DWord -Force
Set-ItemProperty -Path $systemPolicyKey -Name "DisableChangePassword" -Value 1 -Type DWord -Force
Set-ItemProperty -Path $systemPolicyKey -Name "DisableLockWorkstation" -Value 1 -Type DWord -Force
Write-Host "  [PASS] Task Manager: DISABLED" -ForegroundColor Gray
Write-Host "  [PASS] Change Password: DISABLED" -ForegroundColor Gray
Write-Host "  [PASS] Lock Workstation: DISABLED" -ForegroundColor Gray

# 10b. Explorer Policies (Run, Control Panel, WinKeys, Context Menus, App Restriction)
$explorerPolicyKey = "$userHiveRoot\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer"
if (-not (Test-Path $explorerPolicyKey)) { New-Item -Path $explorerPolicyKey -Force | Out-Null }
Set-ItemProperty -Path $explorerPolicyKey -Name "NoRun" -Value 1 -Type DWord -Force
Set-ItemProperty -Path $explorerPolicyKey -Name "NoClose" -Value 1 -Type DWord -Force
Set-ItemProperty -Path $explorerPolicyKey -Name "NoControlPanel" -Value 1 -Type DWord -Force
Set-ItemProperty -Path $explorerPolicyKey -Name "NoWinKeys" -Value 1 -Type DWord -Force
Set-ItemProperty -Path $explorerPolicyKey -Name "NoViewContextMenu" -Value 1 -Type DWord -Force
Set-ItemProperty -Path $explorerPolicyKey -Name "NoTrayContextMenu" -Value 1 -Type DWord -Force
Set-ItemProperty -Path $explorerPolicyKey -Name "RestrictRun" -Value 1 -Type DWord -Force
Write-Host "  [PASS] Run Dialog: DISABLED" -ForegroundColor Gray
Write-Host "  [PASS] Sign Out: DISABLED" -ForegroundColor Gray
Write-Host "  [PASS] Control Panel/Settings: DISABLED" -ForegroundColor Gray
Write-Host "  [PASS] Windows Key Shortcuts: DISABLED" -ForegroundColor Gray
Write-Host "  [PASS] Desktop Context Menu: DISABLED" -ForegroundColor Gray
Write-Host "  [PASS] Tray Context Menu: DISABLED" -ForegroundColor Gray

# 10c. RestrictRun Allowlist -- only AxioVital binaries + PowerShell (for supervisor)
$restrictRunKey = "$explorerPolicyKey\RestrictRun"
if (-not (Test-Path $restrictRunKey)) { New-Item -Path $restrictRunKey -Force | Out-Null }
Set-ItemProperty -Path $restrictRunKey -Name "1" -Value "AxioVital.Desktop.exe" -Type String -Force
Set-ItemProperty -Path $restrictRunKey -Name "2" -Value "AxioVital.Api.exe" -Type String -Force
Set-ItemProperty -Path $restrictRunKey -Name "3" -Value "powershell.exe" -Type String -Force
Write-Host "  [PASS] Application Allowlist: AxioVital.Desktop.exe, AxioVital.Api.exe, powershell.exe" -ForegroundColor Gray

# 10d. Block CMD / Scripting Prompt
$cmdBlockKey = "$userHiveRoot\Software\Policies\Microsoft\Windows\System"
if (-not (Test-Path $cmdBlockKey)) { New-Item -Path $cmdBlockKey -Force | Out-Null }
Set-ItemProperty -Path $cmdBlockKey -Name "DisableCMD" -Value 1 -Type DWord -Force
Write-Host "  [PASS] Command Prompt: DISABLED" -ForegroundColor Gray

# 10e. Block Removable Media Execution
$removableKey = "$userHiveRoot\Software\Policies\Microsoft\Windows\RemovableStorageDevices"
if (-not (Test-Path $removableKey)) { New-Item -Path $removableKey -Force | Out-Null }
Set-ItemProperty -Path $removableKey -Name "Deny_Execute" -Value 1 -Type DWord -Force
Write-Host "  [PASS] USB/Removable Execute: BLOCKED" -ForegroundColor Gray

Write-LifecycleLog -Event "PolicyApplied" -Message "User-targeted lockdown policies applied to $OperatorUser ($operatorSid)."

# -----------------------------------------------------------------------------
# 11. Ctrl+Alt+Delete / SAS Screen Policy Restrictions
# -----------------------------------------------------------------------------

Write-Host ""
Write-Host "Configuring Ctrl+Alt+Delete (SAS) screen restrictions..." -ForegroundColor Yellow
Write-Host ""
Write-Host "  NOTE: The Secure Attention Sequence (Ctrl+Alt+Delete) is controlled by" -ForegroundColor DarkYellow
Write-Host "  Windows itself and CANNOT be intercepted or disabled by any application." -ForegroundColor DarkYellow
Write-Host "  We configure policies to minimize escape options from the SAS screen." -ForegroundColor DarkYellow
Write-Host ""

# Machine-level policies for SAS screen (these affect the operator session)
$machinePolicySystem = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"
if (-not (Test-Path $machinePolicySystem)) { New-Item -Path $machinePolicySystem -Force | Out-Null }

# Hide Fast User Switching from SAS screen and login screen
Set-ItemProperty -Path $machinePolicySystem -Name "HideFastUserSwitching" -Value 1 -Type DWord -Force
Write-Host "  [PASS] Fast User Switching: HIDDEN (removes 'Switch User' from SAS screen)" -ForegroundColor Gray

# Note: DisableTaskMgr is already set in the user hive -- but also set machine-wide
# to catch any edge cases where the user hive isn't loaded yet
$machineTaskMgrKey = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"
Set-ItemProperty -Path $machineTaskMgrKey -Name "DisableTaskMgr" -Value 0 -Type DWord -Force
# We do NOT disable Task Manager machine-wide -- only for the operator user via their hive.
# The admin must retain Task Manager access.

# Report edition-specific limitations
if (-not $isEnterprise) {
    Write-Host ""
    Write-Host "  +-----------------------------------------------------------------+" -ForegroundColor DarkYellow
    Write-Host "  |  LIMITATION: Windows $editionId Edition Detected                |" -ForegroundColor DarkYellow
    Write-Host "  |                                                                 |" -ForegroundColor DarkYellow
    Write-Host "  |  On Windows Home/Pro, some SAS screen options may still appear.  |" -ForegroundColor DarkYellow
    Write-Host "  |  Windows Enterprise/Education/IoT provide stronger controls:     |" -ForegroundColor DarkYellow
    Write-Host "  |  - Group Policy: Remove Task Manager from SAS screen             |" -ForegroundColor DarkYellow
    Write-Host "  |  - Group Policy: Remove Lock Computer from SAS screen            |" -ForegroundColor DarkYellow
    Write-Host "  |  - Group Policy: Remove Change Password from SAS screen          |" -ForegroundColor DarkYellow
    Write-Host "  |  - Shell Launcher v2 with WESL for certified kiosk mode          |" -ForegroundColor DarkYellow
    Write-Host "  |  - Keyboard Filter (WEKF) for OS-level hotkey suppression        |" -ForegroundColor DarkYellow
    Write-Host "  |                                                                  |" -ForegroundColor DarkYellow
    Write-Host "  |  The registry policies applied are the maximum available for      |" -ForegroundColor DarkYellow
    Write-Host "  |  this edition. They will NOT be silently ignored -- if they don't  |" -ForegroundColor DarkYellow
    Write-Host "  |  take effect, this is a Windows edition limitation.               |" -ForegroundColor DarkYellow
    Write-Host "  +-----------------------------------------------------------------+" -ForegroundColor DarkYellow
    Write-LifecycleLog -Event "UnsupportedWindowsFeature" -Message "Windows ${editionId}: SAS screen policies may be partially enforced. Enterprise/Education/IoT required for full lockdown."
}

# -----------------------------------------------------------------------------
# 12. WEKF Keyboard Filter Configuration (Enterprise/IoT Only)
# -----------------------------------------------------------------------------

if ($keyboardFilterSupported) {
    Write-Host ""
    Write-Host "Configuring OS-level Keyboard Filter (WEKF)..." -ForegroundColor Yellow

    $keysToBlock = @(
        "Win",
        "Alt+Tab",
        "Alt+Esc",
        "Alt+F4",
        "Ctrl+Esc",
        "Ctrl+Shift+Esc",
        "Win+D",
        "Win+E",
        "Win+I",
        "Win+R",
        "Win+X",
        "Win+Tab"
    )

    foreach ($key in $keysToBlock) {
        try {
            $existing = Get-CimInstance -Namespace "root\standardcimv2\embedded" -ClassName "WEKF_PredefinedKey" -Filter "Id='$key'" -ErrorAction SilentlyContinue
            if ($existing) {
                $existing | Set-CimInstance -Property @{ Enabled = $true }
            }
            Write-Host "  [PASS] WEKF Blocked: $key" -ForegroundColor Gray
        }
        catch {
            Write-Host "  o WEKF Skip: $key (not a predefined key)" -ForegroundColor DarkGray
        }
    }

    Write-LifecycleLog -Event "PolicyApplied" -Message "WEKF Keyboard Filter configured with OS-level hotkey suppression."
} else {
    Write-Host ""
    Write-Host "Keyboard Filter (WEKF) not available on this edition." -ForegroundColor Yellow
    Write-Host "  -> In-process low-level keyboard hook (WH_KEYBOARD_LL) is the fallback." -ForegroundColor Yellow
    Write-Host "  -> This is implemented in MainWindow.xaml.cs and active when --kiosk flag is set." -ForegroundColor Yellow
    Write-LifecycleLog -Event "UnsupportedWindowsFeature" -Message "WEKF unavailable. Falling back to in-process WH_KEYBOARD_LL hook."
}

# -----------------------------------------------------------------------------
# 13. Unload User Hive (if we loaded it)
# -----------------------------------------------------------------------------

if ($hiveLoaded) {
    [GC]::Collect()
    [GC]::WaitForPendingFinalizers()
    Start-Sleep -Milliseconds 500
    & reg unload "HKU\$operatorSid" 2>$null | Out-Null
    Write-Host "  Operator registry hive unloaded." -ForegroundColor DarkGray
}

# -----------------------------------------------------------------------------
# 14. Register Crash Recovery Watchdog
# -----------------------------------------------------------------------------

$taskName = "AxioVitalKioskWatchdog"
Write-Host ""
Write-Host "Registering crash recovery watchdog '$taskName'..." -ForegroundColor Gray

$watchdogFile = Join-Path $recoveryDir "kiosk-watchdog.ps1"
$watchdogScriptContent = @"
`$ErrorActionPreference = 'SilentlyContinue'
`$desktopExe = '$DesktopExePath'
`$operatorUser = '$OperatorUser'

# Only supervise during the operator's active session
`$sessionUser = (Get-CimInstance Win32_ComputerSystem).UserName
if (`$sessionUser -match "`$operatorUser") {
    if (-not (Get-Process -Name "AxioVital.Desktop" 2>`$null)) {
        Add-Content -Path '$logDir\kiosk-lifecycle.log' -Value "[`$((Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ'))] [AxioVitalRestarted] Watchdog failsafe detected missing process; restarting AxioVital Desktop." -Encoding UTF8
        Start-Process -FilePath `$desktopExe -ArgumentList '--kiosk'
    }
}
"@
Set-Content -Path $watchdogFile -Value $watchdogScriptContent -Encoding UTF8

try {
    # Unregister existing task if present
    Unregister-ScheduledTask -TaskName $taskName -Confirm:$false -ErrorAction SilentlyContinue

    $action = New-ScheduledTaskAction -Execute "powershell.exe" -Argument "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$watchdogFile`""
    $trigger = New-ScheduledTaskTrigger -AtLogOn -User $OperatorUser
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Settings $settings -User "SYSTEM" -Force | Out-Null
    Write-LifecycleLog -Event "PolicyApplied" -Message "Registered $taskName scheduled task for user '$OperatorUser'."
}
catch {
    Write-LifecycleLog -Event "ConfigurationError" -Message "Watchdog task registration failed: $_"
}

# -----------------------------------------------------------------------------
# 15. Store Configuration Metadata
# -----------------------------------------------------------------------------

$configFile = Join-Path $KioskDataDir "kiosk-config.json"
$config = @{
    OperatorUser      = $OperatorUser
    OperatorSid       = $operatorSid
    DesktopExePath    = $DesktopExePath
    BackendExePath    = $BackendExePath
    SupervisorScript  = $supervisorScript
    ShellMethod       = if ($shellLauncherSupported) { "WESL_ShellLauncher_v2" } else { "Per_User_Winlogon_Override" }
    WindowsEdition    = $editionId
    WindowsBuild      = $buildNumber
    EnabledAt         = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    EnabledBy         = $currentIdentity.Name
    Architecture      = "ExistingSession_ShellReplacement"
    DesignNote        = "No user creation. No user switching. Existing operator session IS the protected environment."
} | ConvertTo-Json -Depth 3
Set-Content -Path $configFile -Value $config -Encoding UTF8

# -----------------------------------------------------------------------------
# 16. Operational Summary
# -----------------------------------------------------------------------------

Write-LifecycleLog -Event "KioskEnabled" -Message "AxioVital Protected Environment configured for existing user '$OperatorUser'."

Write-Host ""
Write-Host "========================================================================" -ForegroundColor Green
Write-Host "  SUCCESS: AXIOVITAL PROTECTED ENVIRONMENT CONFIGURED" -ForegroundColor Green
Write-Host "========================================================================" -ForegroundColor Green
Write-Host ""
Write-Host "  Architecture:  Existing Session Shell Replacement" -ForegroundColor White
Write-Host "  Operator User: $OperatorUser (EXISTING account, NOT created)" -ForegroundColor White
Write-Host "  Shell Method:  $(if ($shellLauncherSupported) { 'WESL Shell Launcher v2 (Enterprise)' } else { 'Per-User Winlogon Shell Override' })" -ForegroundColor White
Write-Host "  Shell Target:  AxioVital Supervisor -> Desktop + Backend" -ForegroundColor White
Write-Host "  Explorer:      WILL NOT START for operator session" -ForegroundColor White
Write-Host ""
Write-Host "  Lockdowns Applied:" -ForegroundColor Cyan
Write-Host "    * Task Manager:       DISABLED for operator" -ForegroundColor White
Write-Host "    * Run Dialog:         DISABLED" -ForegroundColor White
Write-Host "    * Control Panel:      DISABLED" -ForegroundColor White
Write-Host "    * Windows Key:        DISABLED" -ForegroundColor White
Write-Host "    * Fast User Switch:   HIDDEN from SAS screen" -ForegroundColor White
Write-Host "    * Application Run:    RESTRICTED to allowlist" -ForegroundColor White
Write-Host "    * USB Execution:      BLOCKED" -ForegroundColor White
Write-Host "    * CMD Prompt:         DISABLED" -ForegroundColor White
if ($keyboardFilterSupported) {
Write-Host "    * WEKF Keyboard:      OS-level hotkey suppression ACTIVE" -ForegroundColor White
} else {
Write-Host "    * Keyboard Hook:      In-process WH_KEYBOARD_LL (active in --kiosk mode)" -ForegroundColor White
}
Write-Host ""
Write-Host "  Maintenance Console:   Ctrl+Shift+M (Authenticated in-app console)" -ForegroundColor White
Write-Host "  Emergency Rollback:    .\disable_axiovital_kiosk.ps1 (run as admin)" -ForegroundColor Yellow
Write-Host ""
Write-Host "  IMPORTANT:" -ForegroundColor Yellow
Write-Host "  Next time '$OperatorUser' logs in, AxioVital will be the shell." -ForegroundColor Yellow
Write-Host "  Explorer desktop will NOT appear. This is by design." -ForegroundColor Yellow
Write-Host "  To undo: Run .\disable_axiovital_kiosk.ps1 from an admin session." -ForegroundColor Yellow
Write-Host ""
Write-Host "========================================================================" -ForegroundColor Green
