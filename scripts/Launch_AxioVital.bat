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
curl.exe -s http://localhost:5000/health 2>nul | findstr /i "Healthy" >nul
if errorlevel 1 (
    echo Starting Backend Service on port 5000...
    start "AxioVital API Backend" /min cmd /c "cd /d "%SCRIPT_DIR%..\..\Native_Backend\AxioVital.Api" 2>nul || cd /d "%SCRIPT_DIR%Native_Backend\AxioVital.Api" 2>nul && set "DOTNET_ROOT=%DOTNET_ROOT%" && set "PATH=%PATH%" && "%DOTNET_EXE%" "%BACKEND_DLL%" --urls http://localhost:5000"
    
    echo Waiting for backend service to become ready...
    for /L %%i in (1,1,10) do (
        ping -n 2 127.0.0.1 >nul
        curl.exe -s http://localhost:5000/health 2>nul | findstr /i "Healthy" >nul
        if not errorlevel 1 goto backend_ready
    )
    echo [WARN] Backend startup took longer than expected. Continuing...
    goto backend_done
    
    :backend_ready
    echo [OK] Backend Service is ready!
    :backend_done
) else (
    echo [OK] Backend Service is already running and healthy.
)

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
