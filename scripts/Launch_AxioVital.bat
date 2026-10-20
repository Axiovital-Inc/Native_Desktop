@echo off
setlocal
title AxioVital Millennium Workstation Launcher

echo ========================================================================
echo   AXIOVITAL MILLENNIUM - SECURE WORKSTATION LAUNCHER
echo ========================================================================
echo.

set "SCRIPT_DIR=%~dp0"
set "DESKTOP_EXE="
set "DOTNET_ROOT=%LOCALAPPDATA%\Microsoft\dotnet"
set "PATH=%LOCALAPPDATA%\Microsoft\dotnet;%PATH%"
set "DOTNET_EXE=%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe"

if exist "%SCRIPT_DIR%..\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe" (
    set "DESKTOP_EXE=%SCRIPT_DIR%..\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe"
    set "BACKEND_DLL=%SCRIPT_DIR%..\..\Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.dll"
) else if exist "%SCRIPT_DIR%Native_Desktop\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe" (
    set "DESKTOP_EXE=%SCRIPT_DIR%Native_Desktop\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe"
    set "BACKEND_DLL=%SCRIPT_DIR%Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.dll"
) else if exist "%SCRIPT_DIR%..\AxioVital.Desktop\bin\Release\net9.0-windows10.0.19041.0\win-x64\AxioVital.Desktop.exe" (
    set "DESKTOP_EXE=%SCRIPT_DIR%..\AxioVital.Desktop\bin\Release\net9.0-windows10.0.19041.0\win-x64\AxioVital.Desktop.exe"
    set "BACKEND_DLL=%SCRIPT_DIR%..\..\Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.dll"
)

echo [1/2] Checking Backend Service on http://localhost:5000...
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$h = try { (Invoke-WebRequest -Uri 'http://localhost:5000/health' -TimeoutSec 2 -UseBasicParsing).StatusCode } catch { 0 }; if ($h -ne 200 -and (Test-Path '%BACKEND_DLL%')) { Start-Process '%DOTNET_EXE%' -ArgumentList '\"%BACKEND_DLL%\" --urls http://localhost:5000' -WindowStyle Hidden }"

echo Waiting for backend to respond...
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$ready = $false; for ($i=0; $i -lt 15; $i++) { try { if ((Invoke-WebRequest -Uri 'http://localhost:5000/health' -TimeoutSec 2 -UseBasicParsing).StatusCode -eq 200) { $ready = $true; break } } catch {}; Start-Sleep -Milliseconds 800 }; if ($ready) { Write-Host 'Backend is healthy!' } else { Write-Host 'Backend startup pending...' }"

echo [2/2] Launching AxioVital in Full-Screen Kiosk Mode...
if exist "%DESKTOP_EXE%" (
    cd /d "%~dp0..\AxioVital.Desktop\bin\publish" 2>nul
    start "" "%DESKTOP_EXE%" --kiosk
    echo AxioVital launched successfully: %DESKTOP_EXE%
) else (
    echo [ERROR] Could not find AxioVital.Desktop.exe!
)

echo.
echo - Full-screen borderless mode active
echo - System hotkey escape protection active
echo - Maintenance console: Press Ctrl+Shift+M
echo.
exit /b 0
