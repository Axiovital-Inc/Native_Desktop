@echo off
REM ============================================================================
REM  AXIOVITAL NATIVE — VERIFY PROTECTED ENVIRONMENT
REM  Runs verify_axiovital_kiosk.ps1 directly in the current console.
REM  Audits all 32 security controls for the existing-session architecture.
REM ============================================================================

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0verify_axiovital_kiosk.ps1" %*
