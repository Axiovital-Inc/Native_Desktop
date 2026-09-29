@echo off
REM ============================================================================
REM  AXIOVITAL NATIVE — ENABLE PROTECTED ENVIRONMENT
REM  Runs enable_axiovital_kiosk.ps1 directly in console.
REM  Architecture: Existing Session Shell Replacement (No user creation)
REM ============================================================================

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0enable_axiovital_kiosk.ps1" %*
