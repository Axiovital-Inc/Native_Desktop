<#
.SYNOPSIS
    Automated Verification Matrix for AxioVital Native Protected Environment.
.DESCRIPTION
    Audits the complete operator lockdown configuration. Verifies all security,
    shell, policy, backend, crash recovery, and administrative controls.

    This version verifies the EXISTING SESSION architecture:
    - Does NOT check for a created user account.
    - Does NOT verify user provisioning.
    - Verifies shell replacement and policy enforcement on the designated operator.

.PARAMETER OperatorUser
    The username of the operator account. Defaults to current user, or reads from saved config.

.PARAMETER BackendApiUrl
    URL to check backend API availability.

.PARAMETER KioskDataDir
    Path to kiosk configuration directory.
#>

[CmdletBinding()]
param(
    [string]$OperatorUser = "",
    [string]$BackendApiUrl = "https://www.quantaforze.com",
    [string]$KioskDataDir = "C:\ProgramData\AxioVital\Kiosk"
)

# Resolve operator user from saved config if not specified
$configFile = Join-Path $KioskDataDir "kiosk-config.json"
if ([string]::IsNullOrWhiteSpace($OperatorUser)) {
    if (Test-Path $configFile) {
        $config = Get-Content $configFile -Raw | ConvertFrom-Json
        $OperatorUser = $config.OperatorUser
    } else {
        $OperatorUser = $env:USERNAME
    }
}

$results = [System.Collections.Generic.List[PSCustomObject]]::new()

function Test-Control {
    param(
        [string]$ItemNumber,
        [string]$Category,
        [string]$Description,
        [scriptblock]$Logic
    )

    $status = "FAIL"
    $detail = ""

    try {
        $passed = & $Logic
        if ($passed -is [bool] -and $passed) {
            $status = "PASS"
            $detail = "Verified"
        }
        elseif ($passed -is [string] -and -not [string]::IsNullOrWhiteSpace($passed)) {
            $status = "PASS"
            $detail = $passed
        }
        else {
            $status = "FAIL"
            $detail = "Condition not met or returned false"
        }
    }
    catch {
        $status = "FAIL"
        $detail = $_.Exception.Message
    }

    $entry = [PSCustomObject]@{
        ItemNumber  = $ItemNumber
        Category    = $Category
        Description = $Description
        Status      = $status
        Detail      = $detail
    }

    $results.Add($entry)
    $color = if ($status -eq "PASS") { "Green" } else { "Red" }
    Write-Host "[$status] Control $ItemNumber [$Category]: $Description" -ForegroundColor $color
}

Write-Host "========================================================================" -ForegroundColor Cyan
Write-Host "   AXIOVITAL NATIVE PROTECTED ENVIRONMENT -- VERIFICATION AUDIT" -ForegroundColor Cyan
Write-Host "   Architecture: Existing Session Shell Replacement" -ForegroundColor Cyan
Write-Host "   Target Operator: $OperatorUser | Backend URL: $BackendApiUrl" -ForegroundColor Cyan
Write-Host "========================================================================" -ForegroundColor Cyan

# Resolve Operator SID & Mount Operator Hive if currently unloaded
$operatorSid = $null
try {
    $account = New-Object System.Security.Principal.NTAccount($OperatorUser)
    $operatorSid = $account.Translate([System.Security.Principal.SecurityIdentifier]).Value
} catch {}

$hiveWasLoaded = $false
if ($operatorSid) {
    if (-not (Test-Path "Registry::HKEY_USERS\$operatorSid")) {
        $userProfileDir = (Get-ItemProperty -Path "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\$operatorSid" -Name "ProfileImagePath" -ErrorAction SilentlyContinue).ProfileImagePath
        if (-not $userProfileDir) { $userProfileDir = "C:\Users\$OperatorUser" }
        $userDat = Join-Path $userProfileDir "NTUSER.DAT"
        if (Test-Path $userDat) {
            & reg load "HKU\$operatorSid" $userDat 2>$null | Out-Null
            $hiveWasLoaded = (Test-Path "Registry::HKEY_USERS\$operatorSid")
        }
    }
}

try {

# ===========================================================================
# ARCHITECTURE VERIFICATION (No user creation, existing session)
# ===========================================================================

# 01: OS Baseline
Test-Control -ItemNumber "01" -Category "OS Baseline" -Description "Windows Version and Edition Detected" -Logic {
    $os = Get-CimInstance Win32_OperatingSystem -ErrorAction SilentlyContinue
    return ($null -ne $os -and $null -ne $os.Caption)
}

# 02: Edition Capability Assessment
Test-Control -ItemNumber "02" -Category "OS Baseline" -Description "Windows Edition Capability Evaluated" -Logic {
    $regKey = "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion"
    $editionId = (Get-ItemProperty -Path $regKey -Name "EditionID" -ErrorAction SilentlyContinue).EditionID
    return ($null -ne $editionId)
}

# 03: Operator Account Exists (NOT created by AxioVital)
Test-Control -ItemNumber "03" -Category "Architecture" -Description "Operator Account '$OperatorUser' Exists (Pre-Existing, Not Created)" -Logic {
    $user = Get-LocalUser -Name $OperatorUser -ErrorAction SilentlyContinue
    return ($null -ne $user)
}

# 04: No Separate AxioVital User Account Created
Test-Control -ItemNumber "04" -Category "Architecture" -Description "No 'AxioVital-Operator' User Account Exists (Architecture Compliance)" -Logic {
    $badUser = Get-LocalUser -Name "AxioVital-Operator" -ErrorAction SilentlyContinue
    return ($null -eq $badUser)
}

# 05: Administrator Separation
Test-Control -ItemNumber "05" -Category "Architecture" -Description "At Least One Separate Administrator Account Retained" -Logic {
    $adminGroup = Get-LocalGroupMember -Group "Administrators" -ErrorAction SilentlyContinue
    $nonOperatorAdmins = $adminGroup | Where-Object { $_.Name -notmatch $OperatorUser }
    return ($nonOperatorAdmins.Count -gt 0)
}

# 06: Kiosk Configuration File Present
Test-Control -ItemNumber "06" -Category "Configuration" -Description "Kiosk Config File Present (kiosk-config.json)" -Logic {
    return (Test-Path $configFile)
}

# 07: Config Architecture Field Correct
Test-Control -ItemNumber "07" -Category "Configuration" -Description "Config Architecture = ExistingSession_ShellReplacement" -Logic {
    if (-not (Test-Path $configFile)) { return $false }
    $cfg = Get-Content $configFile -Raw | ConvertFrom-Json
    return ($cfg.Architecture -eq "ExistingSession_ShellReplacement")
}

# ===========================================================================
# SHELL REPLACEMENT VERIFICATION
# ===========================================================================

# 08: Custom Shell Configured (Explorer Replaced)
Test-Control -ItemNumber "08" -Category "Shell" -Description "Interactive Shell Configured as AxioVital (Explorer Replaced)" -Logic {
    if (-not $operatorSid) { return $false }

    # Check WESL first (Enterprise/IoT)
    try {
        $wesl = Get-CimInstance -Namespace "root\standardcimv2\embedded" -ClassName "WESL_UserSetting" -Filter "Sid='$operatorSid'" -ErrorAction SilentlyContinue
        if ($wesl -and $wesl.Shell -match "AxioVital|Supervisor") { return "WESL: $($wesl.Shell)" }
    } catch {}

    # Then check per-user Winlogon
    $shell = (Get-ItemProperty -Path "Registry::HKEY_USERS\$operatorSid\Software\Microsoft\Windows NT\CurrentVersion\Winlogon" -Name "Shell" -ErrorAction SilentlyContinue).Shell
    if ($null -ne $shell -and ($shell -match "AxioVital" -or $shell -match "Supervisor")) {
        return "Winlogon: $shell"
    }
    return $false
}

# ===========================================================================
# BINARY VERIFICATION
# ===========================================================================

# 09: Desktop Executable
Test-Control -ItemNumber "09" -Category "Binaries" -Description "AxioVital Native Desktop Executable Found" -Logic {
    $paths = @(
        (Join-Path $PSScriptRoot "Native_Desktop\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe"),
        "C:\Program Files\AxioVital\AxioVital.Desktop\AxioVital.Desktop.exe"
    )
    foreach ($p in $paths) {
        if (Test-Path $p) { return $true }
    }
    return $false
}

# 10: Backend Executable
Test-Control -ItemNumber "10" -Category "Binaries" -Description "AxioVital Native Backend Executable Found" -Logic {
    $paths = @(
        (Join-Path $PSScriptRoot "Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.exe"),
        "C:\Program Files\AxioVital\AxioVital.Backend\AxioVital.Api.exe"
    )
    foreach ($p in $paths) {
        if (Test-Path $p) { return $true }
    }
    return $false
}

# 11: Supervisor Script
Test-Control -ItemNumber "11" -Category "Binaries" -Description "Operator Supervisor Script Deployed" -Logic {
    $supPath = Join-Path $PSScriptRoot "Native_Desktop\scripts\kiosk\AxioVitalSupervisor.ps1"
    return (Test-Path $supPath)
}

# ===========================================================================
# POLICY VERIFICATION
# ===========================================================================

# 12: Task Manager Disabled
Test-Control -ItemNumber "12" -Category "Policy" -Description "Task Manager Disabled for Operator" -Logic {
    if (-not $operatorSid) { return $false }
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$operatorSid\Software\Microsoft\Windows\CurrentVersion\Policies\System" -Name "DisableTaskMgr" -ErrorAction SilentlyContinue).DisableTaskMgr
    return ($val -eq 1)
}

# 13: Run Dialog Disabled
Test-Control -ItemNumber "13" -Category "Policy" -Description "Windows Run Dialog Disabled" -Logic {
    if (-not $operatorSid) { return $false }
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$operatorSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" -Name "NoRun" -ErrorAction SilentlyContinue).NoRun
    return ($val -eq 1)
}

# 14: Control Panel Disabled
Test-Control -ItemNumber "14" -Category "Policy" -Description "Control Panel / Settings Blocked" -Logic {
    if (-not $operatorSid) { return $false }
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$operatorSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" -Name "NoControlPanel" -ErrorAction SilentlyContinue).NoControlPanel
    return ($val -eq 1)
}

# 15: Windows Key Shortcuts Blocked
Test-Control -ItemNumber "15" -Category "Policy" -Description "Windows Key Shortcuts Suppressed" -Logic {
    if (-not $operatorSid) { return $false }
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$operatorSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" -Name "NoWinKeys" -ErrorAction SilentlyContinue).NoWinKeys
    return ($val -eq 1)
}

# 16: Context Menus Suppressed
Test-Control -ItemNumber "16" -Category "Policy" -Description "Desktop Context Menus Suppressed" -Logic {
    if (-not $operatorSid) { return $false }
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$operatorSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" -Name "NoViewContextMenu" -ErrorAction SilentlyContinue).NoViewContextMenu
    return ($val -eq 1)
}

# 17: Application Allowlist
Test-Control -ItemNumber "17" -Category "Policy" -Description "Application Allowlist (RestrictRun) Configured" -Logic {
    if (-not $operatorSid) { return $false }
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$operatorSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" -Name "RestrictRun" -ErrorAction SilentlyContinue).RestrictRun
    return ($val -eq 1)
}

# 18: CMD Blocked
Test-Control -ItemNumber "18" -Category "Policy" -Description "Command Prompt Disabled" -Logic {
    if (-not $operatorSid) { return $false }
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$operatorSid\Software\Policies\Microsoft\Windows\System" -Name "DisableCMD" -ErrorAction SilentlyContinue).DisableCMD
    return ($val -eq 1)
}

# 19: USB Execution Blocked
Test-Control -ItemNumber "19" -Category "Policy" -Description "Removable Storage Execution Blocked" -Logic {
    if (-not $operatorSid) { return $false }
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$operatorSid\Software\Policies\Microsoft\Windows\RemovableStorageDevices" -Name "Deny_Execute" -ErrorAction SilentlyContinue).Deny_Execute
    return ($val -eq 1)
}

# ===========================================================================
# SAS SCREEN (Ctrl+Alt+Delete) VERIFICATION
# ===========================================================================

# 20: Fast User Switching Hidden
Test-Control -ItemNumber "20" -Category "SAS Screen" -Description "Fast User Switching Hidden from SAS Screen" -Logic {
    $val = (Get-ItemProperty -Path "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" -Name "HideFastUserSwitching" -ErrorAction SilentlyContinue).HideFastUserSwitching
    return ($val -eq 1)
}

# 21: Lock Workstation Disabled for Operator
Test-Control -ItemNumber "21" -Category "SAS Screen" -Description "Lock Workstation Disabled for Operator" -Logic {
    if (-not $operatorSid) { return $false }
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$operatorSid\Software\Microsoft\Windows\CurrentVersion\Policies\System" -Name "DisableLockWorkstation" -ErrorAction SilentlyContinue).DisableLockWorkstation
    return ($val -eq 1)
}

# 22: Sign Out Disabled for Operator
Test-Control -ItemNumber "22" -Category "SAS Screen" -Description "Sign Out Disabled for Operator (NoClose)" -Logic {
    if (-not $operatorSid) { return $false }
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$operatorSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" -Name "NoClose" -ErrorAction SilentlyContinue).NoClose
    return ($val -eq 1)
}

# ===========================================================================
# APPLICATION-LEVEL SECURITY VERIFICATION
# ===========================================================================

# 23: Low-Level Keyboard Hook in Code
Test-Control -ItemNumber "23" -Category "App Barrier" -Description "Low-Level Keyboard Hook (WH_KEYBOARD_LL) in MainWindow.xaml.cs" -Logic {
    $csPath = Join-Path $PSScriptRoot "Native_Desktop\AxioVital.Desktop\MainWindow.xaml.cs"
    if (Test-Path $csPath) {
        $code = Get-Content $csPath -Raw
        $hasAltTab = ($code -match "VK_TAB") -and ($code -match "VK_MENU")
        $hasWinKeys = ($code -match "VK_LWIN") -and ($code -match "VK_RWIN")
        $hasTaskMgr = ($code -match "VK_ESCAPE") -and ($code -match "VK_CONTROL") -and ($code -match "VK_SHIFT")
        return ($hasAltTab -and $hasWinKeys -and $hasTaskMgr)
    }
    return $false
}

# 24: Fullscreen Borderless Presenter
Test-Control -ItemNumber "24" -Category "App Barrier" -Description "Fullscreen Borderless Presenter Configured in Code" -Logic {
    $csPath = Join-Path $PSScriptRoot "Native_Desktop\AxioVital.Desktop\MainWindow.xaml.cs"
    if (Test-Path $csPath) {
        $code = Get-Content $csPath -Raw
        return ($code -match "AppWindowPresenterKind\.FullScreen")
    }
    return $false
}

# 25: Maintenance Console
Test-Control -ItemNumber "25" -Category "Maintenance" -Description "Protected Maintenance Console (Ctrl+Shift+M) Integrated" -Logic {
    $csPath = Join-Path $PSScriptRoot "Native_Desktop\AxioVital.Desktop\MainWindow.xaml.cs"
    if (Test-Path $csPath) {
        $code = Get-Content $csPath -Raw
        return ($code -match "ToggleMaintenanceConsole" -and $code -match "VK_M")
    }
    return $false
}

# ===========================================================================
# RECOVERY & OPERATIONAL VERIFICATION
# ===========================================================================

# 26: Watchdog Task
Test-Control -ItemNumber "26" -Category "Recovery" -Description "Crash Recovery Watchdog Scheduled Task Registered" -Logic {
    $task = Get-ScheduledTask -TaskName "AxioVitalKioskWatchdog" -ErrorAction SilentlyContinue
    return ($null -ne $task)
}

# 27: Backend API
Test-Control -ItemNumber "27" -Category "Backend" -Description "Backend API Endpoint Reachable" -Logic {
    try {
        $res = Invoke-WebRequest -Uri "$BackendApiUrl/health" -UseBasicParsing -TimeoutSec 2 -ErrorAction Stop
        return ($res.StatusCode -eq 200)
    } catch {}
    try {
        $res = Invoke-WebRequest -Uri "$BackendApiUrl/swagger/v1/swagger.json" -UseBasicParsing -TimeoutSec 2 -ErrorAction Stop
        return ($res.StatusCode -eq 200)
    } catch {}
    return $false
}

# 28: Lifecycle Audit Log
Test-Control -ItemNumber "28" -Category "Auditing" -Description "Lifecycle Audit Log Active" -Logic {
    $logPath = Join-Path $KioskDataDir "logs\kiosk-lifecycle.log"
    return (Test-Path $logPath)
}

# 29: Policy Backup Available
Test-Control -ItemNumber "29" -Category "Recovery" -Description "Configuration Backup Available for Rollback" -Logic {
    $backupPath = Join-Path $KioskDataDir "backup"
    if (-not (Test-Path $backupPath)) { return $false }
    $files = Get-ChildItem -Path $backupPath -Filter "*.reg" -ErrorAction SilentlyContinue
    return ($files.Count -gt 0)
}

# 30: Disable Script Available
Test-Control -ItemNumber "30" -Category "Recovery" -Description "Emergency Shell Rollback Script Available" -Logic {
    $script = Join-Path $PSScriptRoot "..\kiosk\disable_axiovital_kiosk.ps1"
    return (Test-Path $script)
}

# 31: TPM
Test-Control -ItemNumber "31" -Category "Hardware" -Description "Trusted Platform Module (TPM) Present" -Logic {
    try {
        $tpm = Get-Tpm -ErrorAction SilentlyContinue
        if ($tpm -and $tpm.TpmPresent) { return $true }
    } catch {}
    try {
        $pnp = Get-PnpDevice -Class "SecurityDevices" -ErrorAction SilentlyContinue | Where-Object { $_.FriendlyName -match "Trusted Platform Module" -and $_.Status -eq "OK" }
        if ($pnp) { return $true }
    } catch {}
    return $false
}

# 32: Secure Boot
Test-Control -ItemNumber "32" -Category "Hardware" -Description "Secure Boot State" -Logic {
    try {
        $sb = Confirm-SecureBootUEFI -ErrorAction SilentlyContinue
        if ($sb) { return $true }
    } catch {}
    try {
        $state = (Get-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\SecureBoot\State' -Name 'UEFISecureBootEnabled' -ErrorAction SilentlyContinue).UEFISecureBootEnabled
        if ($state -eq 1) { return $true }
    } catch {}
    return $false
}

}
finally {
    if ($hiveWasLoaded -and $operatorSid) {
        [GC]::Collect()
        [GC]::WaitForPendingFinalizers()
        Start-Sleep -Milliseconds 300
        & reg unload "HKU\$operatorSid" 2>$null | Out-Null
    }
}

Write-Host ""
Write-Host "========================================================================" -ForegroundColor Cyan
$passedCount = ($results | Where-Object { $_.Status -eq 'PASS' }).Count
$totalCount = $results.Count
Write-Host "AUDIT COMPLETE: $passedCount / $totalCount Controls Verified." -ForegroundColor $(if ($passedCount -eq $totalCount) { "Green" } else { "Yellow" })
Write-Host "========================================================================" -ForegroundColor Cyan

return $results
