<#
.SYNOPSIS
    Enables the AxioVital Native Protected Environment on a DEDICATED operator session.
.DESCRIPTION
    Entry-point wrapper for enable_axiovital_kiosk.ps1.
    SAFETY GUARD: This script will NEVER apply OS-level lockdown policies to the primary
    interactive developer/administrator account ($env:USERNAME).
    Application kiosk mode is handled directly and safely by AxioVital.Desktop.exe --kiosk.
#>

[CmdletBinding()]
param(
    [string]$OperatorUser = "",
    [string]$DesktopExePath = "",
    [string]$BackendExePath = "",
    [string]$KioskDataDir = "C:\ProgramData\AxioVital\Kiosk",
    [switch]$Force = $false
)

# SAFETY GUARD: Prohibit running shell replacement or RestrictRun policies on the primary account!
if ([string]::IsNullOrWhiteSpace($OperatorUser) -or $OperatorUser -eq $env:USERNAME -or $OperatorUser -eq "HP") {
    Write-Host ""
    Write-Host "========================================================================" -ForegroundColor Yellow
    Write-Host " [SAFETY GUARD] OS-level policy lockdown blocked for primary account." -ForegroundColor Yellow
    Write-Host "========================================================================" -ForegroundColor Yellow
    Write-Host "Applying Windows registry policy overrides (RestrictRun, NoClose, Shell replacement)" -ForegroundColor Gray
    Write-Host "to your primary personal account '$env:USERNAME' locks you out of Windows applications." -ForegroundColor Gray
    Write-Host ""
    Write-Host "AxioVital Desktop now runs safe, application-level Kiosk Mode natively:" -ForegroundColor Green
    Write-Host "  Launch: .\..\Launch_AxioVital.bat (or AxioVital.Desktop.exe --kiosk)" -ForegroundColor Cyan
    Write-Host "  Escape / Maintenance Console: Press Ctrl+Shift+M" -ForegroundColor Cyan
    Write-Host "  Restores normal taskbar and window on exit without touching OS policies." -ForegroundColor Cyan
    Write-Host ""
    return
}

$targetScript = Join-Path $PSScriptRoot "enable_axiovital_kiosk.ps1"
& $targetScript @PSBoundParameters
