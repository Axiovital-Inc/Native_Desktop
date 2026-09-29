<#
.SYNOPSIS
    Removes the obsolete legacy 'AxioVital-Operator' account from Windows SAM database.
.DESCRIPTION
    Complies with the AxioVital Native Existing Session architecture by purging
    the legacy separate user account that was created in previous iterations.
#>

$currentIdentity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($currentIdentity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "Requesting Administrator elevation..." -ForegroundColor Yellow
    Start-Process powershell.exe -Verb RunAs -ArgumentList @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "`"$PSCommandPath`"") -Wait
    exit 0
}

$legacyUser = Get-LocalUser -Name "AxioVital-Operator" -ErrorAction SilentlyContinue
if ($legacyUser) {
    Write-Host "Removing legacy account 'AxioVital-Operator'..." -ForegroundColor Yellow
    Remove-LocalUser -Name "AxioVital-Operator" -ErrorAction Stop
    Write-Host "SUCCESS: Obsolete account 'AxioVital-Operator' has been removed." -ForegroundColor Green
} else {
    Write-Host "AxioVital-Operator account does not exist. System is already compliant." -ForegroundColor Green
}
