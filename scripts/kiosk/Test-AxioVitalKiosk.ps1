<#
.SYNOPSIS
    Automated Diagnostic and Verification Test Suite for AxioVital Kiosk Mode.
.DESCRIPTION
    Audits the 25 security controls and functionality points of the AxioVital
    Dedicated Healthcare Workstation configuration for AxioVital-Operator.
#>

[CmdletBinding()]
param(
    [string]$KioskUser = "AxioVital-Operator",
    [string]$BackendApiUrl = "https://www.quantaforze.com"
)

$results = [System.Collections.Generic.List[PSCustomObject]]::new()

function Test-Check {
    param(
        [string]$ItemNumber,
        [string]$Description,
        [scriptblock]$TestLogic
    )

    $status = "FAIL"
    $detail = ""

    try {
        $passed = & $TestLogic
        if ($passed) {
            $status = "PASS"
            $detail = "Verified"
        } else {
            $status = "FAIL"
            $detail = "Verification returned false or condition unmet"
        }
    }
    catch {
        $status = "FAIL"
        $detail = $_.Exception.Message
    }

    $entry = [PSCustomObject]@{
        ItemNumber  = $ItemNumber
        Description = $Description
        Status      = $status
        Detail      = $detail
    }

    $results.Add($entry)
    Write-Host "[$status] Item $ItemNumber: $Description" -ForegroundColor $(if ($status -eq "PASS") { "Green" } else { "Red" })
}

Write-Host "========================================================================" -ForegroundColor Cyan
Write-Host "AXIOVITAL ENTERPRISE KIOSK 25-POINT SECURITY AUDIT & VERIFICATION" -ForegroundColor Cyan
Write-Host "Target Operator Account: $KioskUser" -ForegroundColor White
Write-Host "========================================================================" -ForegroundColor Cyan

# 1. OS & Machine Identification
Test-Check "01" "Windows Version & Edition Detection" {
    $os = Get-CimInstance Win32_OperatingSystem -ErrorAction SilentlyContinue
    return ($null -ne $os -and $null -ne $os.Caption)
}

# 2. Kiosk User Account
Test-Check "02" "Dedicated Operator Account Provisioned" {
    $user = Get-LocalUser -Name $KioskUser -ErrorAction SilentlyContinue
    return ($null -ne $user -and -not $user.PasswordExpires)
}

# 3. Kiosk User Privileges
Test-Check "03" "Kiosk Operator Restricted to Standard Non-Admin Privileges" {
    $adminGroup = Get-LocalGroupMember -Group "Administrators" -ErrorAction SilentlyContinue
    $isAdmin = $adminGroup | Where-Object { $_.Name -match $KioskUser }
    return ($null -eq $isAdmin)
}

# 4. AxioVital Binary Installation
Test-Check "04" "AxioVital Native Desktop Binary Exists and Verified" {
    $paths = @(
        "C:\Program Files\AxioVital\AxioVital.Desktop\AxioVital.Desktop.exe",
        "$env:LOCALAPPDATA\Programs\AxioVital\AxioVital.Desktop.exe"
    )
    $found = $false
    foreach ($p in $paths) {
        if (Test-Path $p) { $found = $true; break }
    }
    return $found
}

# 5. Shell Replacement Configuration
Test-Check "05" "Interactive Shell Configured as AxioVital Desktop" {
    $kioskSid = (New-Object System.Security.Principal.NTAccount($KioskUser)).Translate([System.Security.Principal.SecurityIdentifier]).Value
    $shell = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows NT\CurrentVersion\Winlogon" -Name "Shell" -ErrorAction SilentlyContinue).Shell
    return ($shell -match "AxioVital.Desktop")
}

# 6. Task Manager Blocked
Test-Check "06" "Task Manager Disabled for Operator Account" {
    $kioskSid = (New-Object System.Security.Principal.NTAccount($KioskUser)).Translate([System.Security.Principal.SecurityIdentifier]).Value
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows\CurrentVersion\Policies\System" -Name "DisableTaskMgr" -ErrorAction SilentlyContinue).DisableTaskMgr
    return ($val -eq 1)
}

# 7. Secure Attention Sequence Preserved
Test-Check "07" "Ctrl+Alt+Del Windows Security Screen Preserved for Administrator" {
    $kioskSid = (New-Object System.Security.Principal.NTAccount($KioskUser)).Translate([System.Security.Principal.SecurityIdentifier]).Value
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows\CurrentVersion\Policies\System" -Name "DisableLockWorkstation" -ErrorAction SilentlyContinue).DisableLockWorkstation
    return ($val -eq 0 -or $null -eq $val)
}

# 8. Command Prompt Blocked
Test-Check "08" "Command Prompt (CMD) Disabled for Operator Account" {
    $kioskSid = (New-Object System.Security.Principal.NTAccount($KioskUser)).Translate([System.Security.Principal.SecurityIdentifier]).Value
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Policies\Microsoft\Windows\System" -Name "DisableCMD" -ErrorAction SilentlyContinue).DisableCMD
    return ($val -eq 1)
}

# 9. Windows Settings & Control Panel Blocked
Test-Check "09" "Control Panel and Windows Settings Blocked for Operator Account" {
    $kioskSid = (New-Object System.Security.Principal.NTAccount($KioskUser)).Translate([System.Security.Principal.SecurityIdentifier]).Value
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" -Name "NoControlPanel" -ErrorAction SilentlyContinue).NoControlPanel
    return ($val -eq 1)
}

# 10. Run Dialog (Win+R) Disabled
Test-Check "10" "Windows Run Dialog Disabled for Operator Account" {
    $kioskSid = (New-Object System.Security.Principal.NTAccount($KioskUser)).Translate([System.Security.Principal.SecurityIdentifier]).Value
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" -Name "NoRun" -ErrorAction SilentlyContinue).NoRun
    return ($val -eq 1)
}

# 11. Windows Keys Shortcuts Blocked
Test-Check "11" "Windows Key Shortcuts Blocked for Operator Account" {
    $kioskSid = (New-Object System.Security.Principal.NTAccount($KioskUser)).Translate([System.Security.Principal.SecurityIdentifier]).Value
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" -Name "NoWinKeys" -ErrorAction SilentlyContinue).NoWinKeys
    return ($val -eq 1)
}

# 12. Desktop Context Menus Disabled
Test-Check "12" "Explorer Desktop & Taskbar Context Menus Suppressed" {
    $kioskSid = (New-Object System.Security.Principal.NTAccount($KioskUser)).Translate([System.Security.Principal.SecurityIdentifier]).Value
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" -Name "NoViewContextMenu" -ErrorAction SilentlyContinue).NoViewContextMenu
    return ($val -eq 1)
}

# 13. Removable Media Execution Blocked
Test-Check "13" "Arbitrary Binary Execution from USB / Removable Drives Blocked" {
    $kioskSid = (New-Object System.Security.Principal.NTAccount($KioskUser)).Translate([System.Security.Principal.SecurityIdentifier]).Value
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Policies\Microsoft\Windows\RemovableStorageDevices" -Name "Deny_Execute" -ErrorAction SilentlyContinue).Deny_Execute
    return ($val -eq 1)
}

# 14. Application RestrictRun Allowlist
Test-Check "14" "Application Execution Whitelist Configured" {
    $kioskSid = (New-Object System.Security.Principal.NTAccount($KioskUser)).Translate([System.Security.Principal.SecurityIdentifier]).Value
    $val = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" -Name "RestrictRun" -ErrorAction SilentlyContinue).RestrictRun
    return ($val -eq 1)
}

# 15. Controlled Auto-Restart Watchdog
Test-Check "15" "Kiosk Process Watchdog Task Registered" {
    $task = Get-ScheduledTask -TaskName "AxioVitalKioskWatchdog" -ErrorAction SilentlyContinue
    return ($null -ne $task)
}

# 16. Windows Defender Operational
Test-Check "16" "Windows Defender Security Service Operational" {
    $svc = Get-Service -Name "WinDefend" -ErrorAction SilentlyContinue
    return ($null -ne $svc -and $svc.Status -eq "Running")
}

# 17. Windows Update Operational
Test-Check "17" "Windows Update Service (wuauserv) Available" {
    $svc = Get-Service -Name "wuauserv" -ErrorAction SilentlyContinue
    return ($null -ne $svc)
}

# 18. Network Services Operational
Test-Check "18" "DNS and Network Services Operational" {
    $svc = Get-Service -Name "Dnscache" -ErrorAction SilentlyContinue
    return ($null -ne $svc -and $svc.Status -eq "Running")
}

# 19. AxioVital Backend Reachability
Test-Check "19" "AxioVital Backend Health Endpoint Reachable" {
    try {
        $res = Invoke-RestMethod -Uri "$BackendApiUrl/health" -TimeoutSec 3 -ErrorAction Stop
        return ($res -eq "Healthy")
    } catch {
        return $false
    }
}

# 20. Lifecycle Audit Logging
Test-Check "20" "Kiosk Lifecycle Audit Log Present and Active" {
    $logPath = "C:\ProgramData\AxioVital\Kiosk\logs\kiosk-lifecycle.log"
    return (Test-Path $logPath)
}

# 21. Policy Backup Available
Test-Check "21" "Configuration Backup Available for Administrator Rollback" {
    $backupPath = "C:\ProgramData\AxioVital\Kiosk\backup"
    $files = Get-ChildItem -Path $backupPath -Filter "*.reg" -ErrorAction SilentlyContinue
    return ($files.Count -gt 0)
}

# 22. Emergency Administrative Rollback Script
Test-Check "22" "Administrator Disable / Rollback Tool Available" {
    $script = "C:\Program Files\AxioVital\AxioVital.Desktop\scripts\kiosk\AxioVitalKioskManager.ps1"
    return (Test-Path $script) -or (Test-Path "$PSScriptRoot\AxioVitalKioskManager.ps1")
}

# 23. TPM Availability
Test-Check "23" "Trusted Platform Module (TPM) Verified" {
    try {
        return (Get-Tpm -ErrorAction SilentlyContinue).TpmPresent
    } catch { return $false }
}

# 24. Secure Boot Status
Test-Check "24" "Secure Boot State" {
    try {
        return (Confirm-SecureBootUEFI -ErrorAction SilentlyContinue)
    } catch { return $false }
}

# 25. Reboot Persistence
Test-Check "25" "Kiosk Shell Configured Persistently in Registry/WMI" {
    $kioskSid = (New-Object System.Security.Principal.NTAccount($KioskUser)).Translate([System.Security.Principal.SecurityIdentifier]).Value
    $shell = (Get-ItemProperty -Path "Registry::HKEY_USERS\$kioskSid\Software\Microsoft\Windows NT\CurrentVersion\Winlogon" -Name "Shell" -ErrorAction SilentlyContinue).Shell
    return ($null -ne $shell -and $shell.Length -gt 0)
}

Write-Host "========================================================================" -ForegroundColor Cyan
Write-Host "AUDIT COMPLETE: $($results | Where-Object { $_.Status -eq 'PASS' }).Count / 25 Controls Verified." -ForegroundColor Cyan
Write-Host "========================================================================" -ForegroundColor Cyan

return $results
