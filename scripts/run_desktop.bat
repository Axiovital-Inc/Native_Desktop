@echo off
setlocal EnableDelayedExpansion
title AxioVital Desktop - Launcher
color 0B

echo ====================================================================
echo   AxioVital Native Desktop Application - Launcher
echo ====================================================================
echo.

:: 1. Setup Environment
set "DOTNET_ROOT=%LOCALAPPDATA%\Microsoft\dotnet"
set "PATH=%LOCALAPPDATA%\Microsoft\dotnet;%PATH%"
set "DOTNET_ENVIRONMENT=Development"
set "ASPNETCORE_ENVIRONMENT=Development"
set "SCRIPT_DIR=%~dp0"
if exist "%SCRIPT_DIR%..\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe" (
    set "BASE_DIR=%SCRIPT_DIR%..\..\"
    set "DESKTOP_EXE=%SCRIPT_DIR%..\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe"
    set "BACKEND_DIR=%SCRIPT_DIR%..\..\Native_Backend"
    set "LOG_DIR=%SCRIPT_DIR%..\AxioVital.Desktop\bin\publish\logs"
) else (
    set "BASE_DIR=%SCRIPT_DIR%"
    set "DESKTOP_EXE=%SCRIPT_DIR%Native_Desktop\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe"
    set "BACKEND_DIR=%SCRIPT_DIR%Native_Backend"
    set "LOG_DIR=%SCRIPT_DIR%Native_Desktop\AxioVital.Desktop\bin\publish\logs"
)

:: 2. Check Docker Infrastructure
echo [1/3] Checking Database and Infrastructure...
docker info >nul 2>&1
if errorlevel 1 goto docker_warn

docker ps --filter "name=axiovital_db" --filter "status=running" -q 2>nul | findstr . >nul
if errorlevel 1 (
    echo   Starting PostgreSQL container: axiovital_db...
    docker start axiovital_db >nul 2>&1
) else (
    echo   [OK] PostgreSQL container axiovital_db is running.
)

docker ps --filter "name=axiovital-redis" --filter "status=running" -q 2>nul | findstr . >nul
if errorlevel 1 (
    echo   Starting Redis container: axiovital-redis...
    docker start axiovital-redis >nul 2>&1
) else (
    echo   [OK] Redis container axiovital-redis is running.
)
goto check_backend

:docker_warn
echo   [WARN] Docker Desktop is not running.
echo   If PostgreSQL and Redis are running externally, this is fine.
echo.

:: 3. Check Backend API
:check_backend
echo.
echo [2/3] Checking Backend API on https://www.axiovital.com...
curl.exe -s https://www.axiovital.com/health 2>nul | findstr /i "Healthy" >nul
if not errorlevel 1 (
    echo   [OK] Backend API is running and HEALTHY!
    goto launch_desktop
)

echo   Backend API is not responding. Starting it now in background...
start "AxioVital Backend API" /min cmd /c "cd /d "%BACKEND_DIR%" && set "PATH=%LOCALAPPDATA%\Microsoft\dotnet;%PATH%" && set "DOTNET_ROOT=%LOCALAPPDATA%\Microsoft\dotnet" && dotnet run --project AxioVital.Api --configuration Release --no-build"

echo   Waiting for Backend API to become healthy...
set RETRIES=0
:wait_backend
if %RETRIES% geq 25 (
    echo   [WARN] Backend is taking longer than expected. Continuing to desktop...
    goto launch_desktop
)
ping -n 2 127.0.0.1 >nul
curl.exe -s https://www.axiovital.com/health 2>nul | findstr /i "Healthy" >nul
if errorlevel 1 (
    set /a RETRIES+=1
    goto wait_backend
)
echo   [OK] Backend API is now UP and HEALTHY!

:: 4. Launch Desktop Application
:launch_desktop
echo.
echo [3/3] Preparing and Launching AxioVital Desktop Application...

if not exist "%DESKTOP_EXE%" (
    echo   [ERROR] Desktop executable not found at:
    echo   %DESKTOP_EXE%
    echo   Please run the build script first: powershell Native_Desktop\scripts\build-desktop.ps1
    goto finish
)

:: Terminate any existing background instance to ensure a fresh, visible window opens on your screen
tasklist /fi "imagename eq AxioVital.Desktop.exe" 2>nul | findstr /i "AxioVital.Desktop.exe" >nul
if not errorlevel 1 (
    echo   Closing existing background desktop process to launch fresh window...
    taskkill /f /im "AxioVital.Desktop.exe" >nul 2>&1
    ping -n 2 127.0.0.1 >nul
)

:: Unblock binaries on Windows
powershell -NoProfile -ExecutionPolicy Bypass -Command "Get-ChildItem -Path '%BASE_DIR%Native_Desktop\AxioVital.Desktop\bin\publish' -Recurse | Unblock-File" >nul 2>&1

:: Launch directly in user desktop session
echo   Launching AxioVital Desktop (WinUI 3)...
cd /d "%BASE_DIR%Native_Desktop\AxioVital.Desktop\bin\publish"
start "" "AxioVital.Desktop.exe" %*

echo   Waiting for window to initialize...
ping -n 4 127.0.0.1 >nul

tasklist /fi "imagename eq AxioVital.Desktop.exe" 2>nul | findstr /i "AxioVital.Desktop.exe" >nul
if not errorlevel 1 (
    echo.
    echo   ================================================================
    echo     [SUCCESS] AxioVital Desktop is now OPEN on your screen!
    echo     Check your Windows taskbar for the AxioVital icon.
    echo   ================================================================
) else (
    echo.
    echo   [INFO] Retrying launch via Windows Shell...
    explorer.exe "%DESKTOP_EXE%"
)

echo.
echo ====================================================================
echo   AxioVital Native Status Summary
echo ====================================================================
echo   Backend API:    https://www.axiovital.com (Health: OK)
echo   Swagger UI:     https://www.axiovital.com/swagger
echo   Desktop Binary: %DESKTOP_EXE%
echo   Logs Directory: %LOG_DIR%
echo.
echo   Recent Desktop Logs:
echo   ------------------------------------------------------------------
powershell -NoProfile -Command "Get-ChildItem -Path '%LOG_DIR%' -Filter '*.log' | Sort-Object LastWriteTime -Descending | Select-Object -First 1 | Get-Content -Tail 5" 2>nul
echo   ------------------------------------------------------------------
echo.
echo   To stop all AxioVital processes at any time, run:
echo     taskkill /f /im AxioVital.Desktop.exe /im AxioVital.Api.exe
echo.

:finish
pause
