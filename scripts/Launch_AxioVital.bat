@echo off
setlocal
title AxioVital Millennium Workstation Launcher

echo ========================================================================
echo   AXIOVITAL MILLENNIUM - SECURE WORKSTATION LAUNCHER
echo ========================================================================
echo.

set "SCRIPT_DIR=%~dp0"
set "DESKTOP_EXE="
set "DESKTOP_DIR="
set "BACKEND_DLL="
set "BACKEND_DIR="

:: Locate .NET executable
set "DOTNET_EXE="
if exist "%LOCALAPPDATA%\dotnet\dotnet.exe" (
    set "DOTNET_EXE=%LOCALAPPDATA%\dotnet\dotnet.exe"
    set "DOTNET_ROOT=%LOCALAPPDATA%\dotnet"
) else if exist "%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe" (
    set "DOTNET_EXE=%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe"
    set "DOTNET_ROOT=%LOCALAPPDATA%\Microsoft\dotnet"
) else if exist "C:\Program Files\dotnet\dotnet.exe" (
    set "DOTNET_EXE=C:\Program Files\dotnet\dotnet.exe"
    set "DOTNET_ROOT=C:\Program Files\dotnet"
) else (
    set "DOTNET_EXE=dotnet"
)

:: Locate Desktop and Backend binaries
if exist "%SCRIPT_DIR%..\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe" (
    set "DESKTOP_EXE=%SCRIPT_DIR%..\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe"
    set "DESKTOP_DIR=%SCRIPT_DIR%..\AxioVital.Desktop\bin\publish"
    set "BACKEND_DLL=%SCRIPT_DIR%..\..\Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.dll"
    set "BACKEND_DIR=%SCRIPT_DIR%..\..\Native_Backend\AxioVital.Api"
) else if exist "%SCRIPT_DIR%Native_Desktop\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe" (
    set "DESKTOP_EXE=%SCRIPT_DIR%Native_Desktop\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe"
    set "DESKTOP_DIR=%SCRIPT_DIR%Native_Desktop\AxioVital.Desktop\bin\publish"
    set "BACKEND_DLL=%SCRIPT_DIR%Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.dll"
    set "BACKEND_DIR=%SCRIPT_DIR%Native_Backend\AxioVital.Api"
) else if exist "%SCRIPT_DIR%..\AxioVital.Desktop\bin\Release\net9.0-windows10.0.19041.0\win-x64\AxioVital.Desktop.exe" (
    set "DESKTOP_EXE=%SCRIPT_DIR%..\AxioVital.Desktop\bin\Release\net9.0-windows10.0.19041.0\win-x64\AxioVital.Desktop.exe"
    set "DESKTOP_DIR=%SCRIPT_DIR%..\AxioVital.Desktop\bin\Release\net9.0-windows10.0.19041.0\win-x64"
    set "BACKEND_DLL=%SCRIPT_DIR%..\..\Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.dll"
    set "BACKEND_DIR=%SCRIPT_DIR%..\..\Native_Backend\AxioVital.Api"
)

if not exist "%BACKEND_DLL%" if exist "%BACKEND_DIR%\bin\Debug\net9.0\AxioVital.Api.dll" (
    set "BACKEND_DLL=%BACKEND_DIR%\bin\Debug\net9.0\AxioVital.Api.dll"
)

echo [1/2] Checking Backend Service on http://localhost:5000...
curl.exe -s http://localhost:5000/health 2>nul | findstr /i "Healthy" >nul
if not errorlevel 1 goto backend_running

echo Starting Backend Service on port 5000...
if exist "%BACKEND_DIR%" pushd "%BACKEND_DIR%"
if exist "%BACKEND_DLL%" (
    start "AxioVital API Backend" /min "%DOTNET_EXE%" "%BACKEND_DLL%" --urls http://localhost:5000
) else (
    start "AxioVital API Backend" /min "%DOTNET_EXE%" run --project "%BACKEND_DIR%" --configuration Release --urls http://localhost:5000
)
if exist "%BACKEND_DIR%" popd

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
goto backend_done

:backend_running
echo [OK] Backend Service is already running and healthy.

:backend_done

echo [2/2] Launching AxioVital in Full-Screen Kiosk Mode...
if not exist "%DESKTOP_EXE%" goto desktop_missing

if exist "%DESKTOP_DIR%" cd /d "%DESKTOP_DIR%"
start "" "%DESKTOP_EXE%" --kiosk
echo AxioVital launched successfully: %DESKTOP_EXE%
goto finish

:desktop_missing
echo [ERROR] Could not find AxioVital.Desktop.exe!
exit /b 1

:finish
echo.
echo - Full-screen borderless mode active
echo - System hotkey escape protection active
echo - Maintenance console: Press Ctrl+Shift+M
echo.
exit /b 0
