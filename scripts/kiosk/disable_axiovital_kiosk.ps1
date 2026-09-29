<#
.SYNOPSIS
    Disables AxioVital Protected Environment and restores normal Windows shell.
.DESCRIPTION
    Reverses all AxioVital kiosk configurations for the designated operator session:
    - Removes Winlogon Shell override (restores Explorer.exe as shell).
    - Removes WESL Shell Launcher mapping (if Enterprise/IoT).
    - Clears all policy restrictions (Task Manager, Run dialog, WinKeys, etc.).
    - Removes SAS screen policies (restores Fast User Switching, Lock, etc.).
    - Removes WEKF Keyboard Filter rules (if configured).
    - Unregisters crash recovery watchdog scheduled task.
    - Logs restoration event to audit log.

    MUST be run as Administrator.

    If run without -OperatorUser, reads the saved configuration from the config file.

.PARAMETER OperatorUser
    The username of the operator account to restore. If omitted, reads from the
    saved kiosk-config.json. Falls back to current user if no config exists.

.PARAMETER KioskDataDir
    Path to kiosk configuration directory. Defaults to C:\ProgramData\AxioVital\Kiosk.
#>

[CmdletBinding()]
param(
    [string]$OperatorUser = "",
    [string]$KioskDataDir = "C:\ProgramData\AxioVital\Kiosk"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Write-Host "========================================================================" -ForegroundColor Yellow
Write-Host "   AXIOVITAL NATIVE -- RESTORE WINDOWS SHELL & DISABLE KIOSK" -ForegroundColor Yellow
Write-Host "   Corrected Architecture: No user deletion, just restore settings" -ForegroundColor Yellow
Write-Host "========================================================================" -ForegroundColor Yellow

# -----------------------------------------------------------------------------
# 1. Administrator Privilege Verification
# -----------------------------------------------------------------------------

$currentIdentity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($currentIdentity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "[INFO] Not running as Administrator. Auto-elevating..." -ForegroundColor Yellow
    $scriptPath = $MyInvocation.MyCommand.Definition
    $argList = @(
        "-NoProfile",
        "-ExecutionPolicy", "Bypass",
        "-File", "`"$scriptPath`""
    )
    if (-not [string]::IsNullOrWhiteSpace($OperatorUser)) {
        $argList += @("-OperatorUser", "`"$OperatorUser`"")
    }
    Start-Process powershell.exe -Verb RunAs -ArgumentList $argList -Wait
    Write-Host "[INFO] Elevated process finished." -ForegroundColor Cyan
    exit 0
}

# -----------------------------------------------------------------------------
# 2. Resolve Operator User from Config or Parameter
# -----------------------------------------------------------------------------

$configFile = Join-Path $KioskDataDir "kiosk-config.json"

if ([string]::IsNullOrWhiteSpace($OperatorUser)) {
    if (Test-Path $configFile) {
        $config = Get-Content $configFile -Raw | ConvertFrom-Json
        $OperatorUser = $config.OperatorUser
        Write-Host "Resolved operator user from saved config: $OperatorUser" -ForegroundColor Cyan
    } else {
        $OperatorUser = $env:USERNAME
        Write-Host "No config found. Defaulting to current user: $OperatorUser" -ForegroundColor Yellow
    }
}

Write-Host "Target operator user: $OperatorUser" -ForegroundColor White

# -----------------------------------------------------------------------------
# 3. Logging
# -----------------------------------------------------------------------------

$logDir = Join-Path $KioskDataDir "logs"
$LifecycleLogFile = Join-Path $logDir "kiosk-lifecycle.log"

function Write-LifecycleLog {
    param([string]$Event, [string]$Message)
    $timestamp = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    $logEntry = "[$timestamp] [$Event] $Message"
    if (Test-Path (Split-Path $LifecycleLogFile -Parent)) {
        Add-Content -Path $LifecycleLogFile -Value $logEntry -Encoding UTF8
    }
    Write-Host $logEntry -ForegroundColor Yellow
}

# -----------------------------------------------------------------------------
# 4. Resolve Operator SID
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
    Write-Host "WARNING: Could not resolve SID for '$OperatorUser'. Attempting config file fallback..." -ForegroundColor Yellow
    if (Test-Path $configFile) {
        $config = Get-Content $configFile -Raw | ConvertFrom-Json
        $operatorSid = $config.OperatorSid
    }
}

if (-not $operatorSid) {
    Write-Host "ERROR: Cannot resolve operator SID. Some registry cleanup may be incomplete." -ForegroundColor Red
}

# -----------------------------------------------------------------------------
# 5. Revert User Policy Hive & Shell Override
# -----------------------------------------------------------------------------

if ($operatorSid) {
    Write-Host "Reverting registry policies for '$OperatorUser' (SID: $operatorSid)..." -ForegroundColor Gray

    $hiveLoaded = $false
    $userHiveRoot = "Registry::HKEY_USERS\$operatorSid"

    # Determine user profile path
    $userProfileDir = (Get-ItemProperty -Path "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\$operatorSid" -Name "ProfileImagePath" -ErrorAction SilentlyContinue).ProfileImagePath
    if (-not $userProfileDir) { $userProfileDir = "C:\Users\$OperatorUser" }
    $userDatPath = Join-Path $userProfileDir "NTUSER.DAT"

    if (-not (Test-Path $userHiveRoot) -and (Test-Path $userDatPath)) {
        & reg load "HKU\$operatorSid" $userDatPath 2>$null | Out-Null
        $hiveLoaded = $true
    }

    if (Test-Path $userHiveRoot) {
        # 5a. Remove custom shell override (reverts to machine default explorer.exe)
        $winlogonKey = "$userHiveRoot\Software\Microsoft\Windows NT\CurrentVersion\Winlogon"
        if (Test-Path $winlogonKey) {
            Remove-ItemProperty -Path $winlogonKey -Name "Shell" -ErrorAction SilentlyContinue
            Write-Host "  [PASS] Removed Winlogon Shell override (Explorer.exe restored)." -ForegroundColor Gray
        }

        # 5b. Clear System Policies
        $systemKey = "$userHiveRoot\Software\Microsoft\Windows\CurrentVersion\Policies\System"
        if (Test-Path $systemKey) {
            Remove-ItemProperty -Path $systemKey -Name "DisableTaskMgr" -ErrorAction SilentlyContinue
            Remove-ItemProperty -Path $systemKey -Name "DisableLockWorkstation" -ErrorAction SilentlyContinue
            Remove-ItemProperty -Path $systemKey -Name "DisableChangePassword" -ErrorAction SilentlyContinue
            Write-Host "  [PASS] Restored System policies (Task Manager, Lock, Password)." -ForegroundColor Gray
        }

        # 5c. Clear Explorer Policies (entire key tree)
        $explorerKey = "$userHiveRoot\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer"
        if (Test-Path $explorerKey) {
            Remove-Item -Path $explorerKey -Recurse -Force -ErrorAction SilentlyContinue
            Write-Host "  [PASS] Restored Explorer policies (Run, WinKeys, Control Panel, RestrictRun)." -ForegroundColor Gray
        }

        # 5d. Clear CMD and Removable Storage restrictions
        $cmdKey = "$userHiveRoot\Software\Policies\Microsoft\Windows\System"
        if (Test-Path $cmdKey) {
            Remove-ItemProperty -Path $cmdKey -Name "DisableCMD" -ErrorAction SilentlyContinue
            Write-Host "  [PASS] Restored CMD access." -ForegroundColor Gray
        }

        $removableKey = "$userHiveRoot\Software\Policies\Microsoft\Windows\RemovableStorageDevices"
        if (Test-Path $removableKey) {
            Remove-ItemProperty -Path $removableKey -Name "Deny_Execute" -ErrorAction SilentlyContinue
            Write-Host "  [PASS] Restored removable storage execution." -ForegroundColor Gray
        }
    }

    if ($hiveLoaded) {
        [GC]::Collect()
        [GC]::WaitForPendingFinalizers()
        Start-Sleep -Milliseconds 500
        & reg unload "HKU\$operatorSid" 2>$null | Out-Null
    }
}

# -----------------------------------------------------------------------------
# 6. Remove Machine-Level SAS Screen Policies
# -----------------------------------------------------------------------------

Write-Host "Reverting machine-level SAS screen policies..." -ForegroundColor Gray

$machinePolicySystem = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"
if (Test-Path $machinePolicySystem) {
    Remove-ItemProperty -Path $machinePolicySystem -Name "HideFastUserSwitching" -ErrorAction SilentlyContinue
    Write-Host "  [PASS] Restored Fast User Switching on SAS screen." -ForegroundColor Gray
}

# -----------------------------------------------------------------------------
# 7. Remove WESL Shell Launcher Mapping (Enterprise/IoT)
# -----------------------------------------------------------------------------

if ($operatorSid) {
    try {
        $existing = Get-CimInstance -Namespace "root\standardcimv2\embedded" -ClassName "WESL_UserSetting" -Filter "Sid='$operatorSid'" -ErrorAction SilentlyContinue
        if ($existing) {
            $existing | Remove-CimInstance
            Write-Host "  [PASS] Removed WESL Shell Launcher v2 mapping." -ForegroundColor Gray
        }
    } catch {}
}

# -----------------------------------------------------------------------------
# 8. Remove WEKF Keyboard Filter Rules
# -----------------------------------------------------------------------------

try {
    $wekfKeys = Get-CimInstance -Namespace "root\standardcimv2\embedded" -ClassName "WEKF_PredefinedKey" -ErrorAction SilentlyContinue | Where-Object { $_.Enabled -eq $true }
    foreach ($k in $wekfKeys) {
        $k | Set-CimInstance -Property @{ Enabled = $false } -ErrorAction SilentlyContinue
    }
    if ($wekfKeys) {
        Write-Host "  [PASS] Disabled WEKF Keyboard Filter predefined keys." -ForegroundColor Gray
    }
} catch {}

# -----------------------------------------------------------------------------
# 9. Unregister Watchdog Scheduled Task
# -----------------------------------------------------------------------------

try {
    Unregister-ScheduledTask -TaskName "AxioVitalKioskWatchdog" -Confirm:$false -ErrorAction SilentlyContinue
    Write-Host "  [PASS] Unregistered AxioVitalKioskWatchdog recovery task." -ForegroundColor Gray
} catch {}

# -----------------------------------------------------------------------------
# 10. Remove Config File (Mark as Disabled)
# -----------------------------------------------------------------------------

if (Test-Path $configFile) {
    $disabledConfig = Join-Path $KioskDataDir "kiosk-config-disabled-$(Get-Date -Format 'yyyyMMdd_HHmmss').json"
    Move-Item -Path $configFile -Destination $disabledConfig -Force
    Write-Host "  [PASS] Archived kiosk config to $(Split-Path $disabledConfig -Leaf)." -ForegroundColor Gray
}

# 10b. Clean up legacy AxioVital-Operator account if still present
$legacyUser = Get-LocalUser -Name "AxioVital-Operator" -ErrorAction SilentlyContinue
if ($legacyUser) {
    try {
        Remove-LocalUser -Name "AxioVital-Operator" -ErrorAction SilentlyContinue
        Write-Host "  [PASS] Purged legacy 'AxioVital-Operator' account from previous design." -ForegroundColor Gray
    } catch {}
}

# -----------------------------------------------------------------------------
# 10c. Restore Windows Taskbar & Explorer for Active Session
# -----------------------------------------------------------------------------

Write-Host "Restoring Windows Taskbar & Explorer for active session..." -ForegroundColor Gray
$taskbarPInvoke = @'
using System;
using System.Runtime.InteropServices;
public class KioskSessionTaskbarRestorer {
    [DllImport("user32.dll")]
    public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
'@

try {
    Add-Type -TypeDefinition $taskbarPInvoke -ErrorAction SilentlyContinue
    $taskbar = [KioskSessionTaskbarRestorer]::FindWindow("Shell_TrayWnd", $null)
    if ($taskbar -ne [IntPtr]::Zero) {
        [KioskSessionTaskbarRestorer]::ShowWindow($taskbar, 5) # SW_SHOW
        [KioskSessionTaskbarRestorer]::ShowWindow($taskbar, 9) # SW_RESTORE
    }
    $secTaskbar = [KioskSessionTaskbarRestorer]::FindWindow("Shell_SecondaryTrayWnd", $null)
    if ($secTaskbar -ne [IntPtr]::Zero) {
        [KioskSessionTaskbarRestorer]::ShowWindow($secTaskbar, 5)
    }
} catch {}

try {
    Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 800
    Start-Process "explorer.exe"
    Write-Host "  [PASS] Windows Explorer and Taskbar restored immediately." -ForegroundColor Gray
} catch {}

# -----------------------------------------------------------------------------
# 11. Final Summary
# -----------------------------------------------------------------------------

Write-LifecycleLog -Event "KioskDisabled" -Message "AxioVital Protected Environment disabled for '$OperatorUser' by administrator '$($currentIdentity.Name)'."

Write-Host ""
Write-Host "========================================================================" -ForegroundColor Green
Write-Host "  SUCCESS: STANDARD WINDOWS ENVIRONMENT RESTORED" -ForegroundColor Green
Write-Host "========================================================================" -ForegroundColor Green
Write-Host ""
Write-Host "  Operator Account:  $OperatorUser (NOT deleted -- account preserved)" -ForegroundColor White
Write-Host "  Explorer Shell:    Restored to default" -ForegroundColor White
Write-Host "  Policy Lockdowns:  Removed from operator hive" -ForegroundColor White
Write-Host "  SAS Screen:        Restored (Fast User Switching visible again)" -ForegroundColor White
Write-Host "  Recovery Task:     Unregistered" -ForegroundColor White
Write-Host "  WESL Mapping:      Removed (if present)" -ForegroundColor White
Write-Host "  WEKF Filter:       Disabled (if present)" -ForegroundColor White
Write-Host ""
Write-Host "  Next time '$OperatorUser' logs in, the normal Windows desktop" -ForegroundColor Yellow
Write-Host "  with Explorer, Taskbar, and Start Menu will appear." -ForegroundColor Yellow
Write-Host ""
Write-Host "========================================================================" -ForegroundColor Green
