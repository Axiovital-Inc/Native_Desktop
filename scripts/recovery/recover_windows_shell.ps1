# Emergency Shell Recovery — Run from Safe Mode or Admin RDP session
# Restores Explorer.exe as the shell for ALL users (machine-wide fallback)

# Reset machine-wide Winlogon shell to Explorer
Set-ItemProperty -Path "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon" -Name "Shell" -Value "explorer.exe" -Type String -Force

# Try to reset current user's shell too
$currentSid = ([Security.Principal.WindowsIdentity]::GetCurrent()).User.Value
$userShellKey = "Registry::HKEY_USERS\$currentSid\Software\Microsoft\Windows NT\CurrentVersion\Winlogon"
if (Test-Path $userShellKey) {
    Remove-ItemProperty -Path $userShellKey -Name "Shell" -ErrorAction SilentlyContinue
}

# Remove SAS screen restrictions
Remove-ItemProperty -Path "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" -Name "HideFastUserSwitching" -ErrorAction SilentlyContinue

Write-Host "Shell restored to explorer.exe. Restart the machine or log off/on." -ForegroundColor Green
