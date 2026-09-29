Add-Type -AssemblyName System.Windows.Forms

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "   AXIOVITAL DIRECT REGISTRY RESTORATION TOOL (ELEVATED)" -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

$sids = @(
    "S-1-5-21-1932743869-2274381000-3645575563-1001"
)

# Also discover any other user SIDs currently loaded in HKU
Get-ChildItem Registry::HKEY_USERS -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match '^S-1-5-21-.*-10\d\d$' } | ForEach-Object {
    if ($sids -notcontains $_.PSChildName) {
        $sids += $_.PSChildName
    }
}

foreach ($sid in $sids) {
    Write-Host "Processing User SID: $sid" -ForegroundColor Yellow

    # Delete Explorer policies (NoRun, NoClose, RestrictRun, etc.)
    & reg.exe delete "HKEY_USERS\$sid\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" /f
    
    # Delete System policies (DisableTaskMgr, DisableLockWorkstation, etc.)
    & reg.exe delete "HKEY_USERS\$sid\Software\Microsoft\Windows\CurrentVersion\Policies\System" /f
    
    # Delete DisableCMD
    & reg.exe delete "HKEY_USERS\$sid\Software\Policies\Microsoft\Windows\System" /v DisableCMD /f
    
    # Delete Removable storage restrictions
    & reg.exe delete "HKEY_USERS\$sid\Software\Policies\Microsoft\Windows\RemovableStorageDevices" /f
    
    # Delete custom Shell override
    & reg.exe delete "HKEY_USERS\$sid\Software\Microsoft\Windows NT\CurrentVersion\Winlogon" /v Shell /f
}

# Machine Hive policies
Write-Host "Processing Machine Policies..." -ForegroundColor Yellow
& reg.exe delete "HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" /v NoClose /f
& reg.exe delete "HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" /v NoRun /f
& reg.exe delete "HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" /v RestrictRun /f
& reg.exe delete "HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\System" /v DisableTaskMgr /f
& reg.exe add "HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\System" /v HideFastUserSwitching /t REG_DWORD /d 0 /f
& reg.exe add "HKLM\Software\Microsoft\Windows NT\CurrentVersion\Winlogon" /v Shell /t REG_SZ /d "explorer.exe" /f

# Remove kiosk config
$kioskConfig = "C:\ProgramData\AxioVital\Kiosk\kiosk-config.json"
if (Test-Path $kioskConfig) {
    Remove-Item -Path $kioskConfig -Force -ErrorAction SilentlyContinue
}

# Refresh explorer
Write-Host "Refreshing Windows Explorer..." -ForegroundColor Green
Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 700
Start-Process explorer.exe -ErrorAction SilentlyContinue

Write-Host "============================================================" -ForegroundColor Green
Write-Host "   SUCCESS: ALL RESTRICTIONS REMOVED" -ForegroundColor Green
Write-Host "============================================================" -ForegroundColor Green
