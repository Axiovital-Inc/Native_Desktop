<#
.SYNOPSIS
    Disables the AxioVital Native Protected Environment and restores normal Windows shell.
.DESCRIPTION
    Entry-point wrapper for disable_axiovital_kiosk.ps1.
    Reverses all AxioVital protected environment configurations for the designated operator session:
    - Removes Winlogon Shell override (restores Explorer.exe as shell).
    - Clears all policy restrictions (Task Manager, Run dialog, WinKeys, etc.).
    - Removes SAS screen policies (restores Fast User Switching, Lock, etc.).
    - Unregisters crash recovery watchdog scheduled task.
    - Preserves all user accounts (never deletes any accounts).
#>

[CmdletBinding()]
param(
    [string]$OperatorUser = "",
    [string]$KioskDataDir = "C:\ProgramData\AxioVital\Kiosk"
)

$targetScript = Join-Path $PSScriptRoot "disable_axiovital_kiosk.ps1"
& $targetScript @PSBoundParameters
