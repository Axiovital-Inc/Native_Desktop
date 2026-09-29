@echo off
setlocal
title AxioVital Millennium Workstation Launcher

echo ========================================================================
echo   AXIOVITAL MILLENNIUM - SECURE WORKSTATION LAUNCHER
echo ========================================================================
echo.

set "SCRIPT_DIR=%~dp0"
set "DESKTOP_EXE=%SCRIPT_DIR%Native_Desktop\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe"
set "BACKEND_EXE=%SCRIPT_DIR%Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.exe"

if not exist "%DESKTOP_EXE%" (
    set "DESKTOP_EXE=%SCRIPT_DIR%Native_Desktop\AxioVital.Desktop\bin\Release\net9.0-windows10.0.19041.0\win-x64\AxioVital.Desktop.exe"
)

echo [1/2] Checking Backend Service on http://localhost:5000...
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$h = try { (Invoke-WebRequest -Uri 'http://localhost:5000/health' -TimeoutSec 2 -UseBasicParsing).StatusCode } catch { 0 }; if ($h -ne 200 -and (Test-Path '%BACKEND_EXE%')) { Start-Process '%BACKEND_EXE%' -ArgumentList '--urls http://localhost:5000' -WindowStyle Hidden }"

echo [2/2] Launching AxioVital in Full-Screen Kiosk Mode...
start "" "%DESKTOP_EXE%" --kiosk

echo.
echo AxioVital launched successfully.
echo - Full-screen borderless mode active
echo - System hotkey escape protection active
echo - Maintenance console: Press Ctrl+Shift+M
echo.
exit /b 0
