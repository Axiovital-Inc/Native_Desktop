@echo off
REM ============================================================================
REM  AXIOVITAL NATIVE — DISABLE PROTECTED ENVIRONMENT
REM  Runs disable_axiovital_kiosk.ps1 directly in console.
REM  Restores Explorer.exe as shell. Does NOT delete any user accounts.
REM ============================================================================

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0disable_axiovital_kiosk.ps1" %*
