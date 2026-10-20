@echo off
title AxioVital Native - Full System Launcher
color 0B

echo ============================================================
echo   AxioVital Native - Local Development System Launcher
echo ============================================================
echo.

:: ---- Set .NET SDK Path ----
set "DOTNET_ROOT=%LOCALAPPDATA%\Microsoft\dotnet"
set "PATH=%LOCALAPPDATA%\Microsoft\dotnet;%PATH%"
set "DOTNET_ENVIRONMENT=Development"
set "ASPNETCORE_ENVIRONMENT=Development"

:: ---- Step 1: Verify Docker Containers ----
echo [1/4] Checking Docker infrastructure: PostgreSQL, Redis...
docker info >nul 2>&1
if errorlevel 1 (
    echo   [WARN] Docker not available or not running.
    echo   Please ensure PostgreSQL and Redis are accessible.
) else (
    docker ps --filter "name=axiovital_db" --filter "status=running" -q 2>nul | findstr . >nul
    if errorlevel 1 (
        echo   Starting PostgreSQL container axiovital_db...
        docker start axiovital_db >nul 2>&1
    ) else (
        echo   PostgreSQL: OK
    )
    docker ps --filter "name=axiovital-redis" --filter "status=running" -q 2>nul | findstr . >nul
    if errorlevel 1 (
        echo   Starting Redis container axiovital-redis...
        docker start axiovital-redis >nul 2>&1
    ) else (
        echo   Redis: OK
    )
)
echo.

:: ---- Step 2: Check / Start Backend API ----
echo [2/4] Checking AxioVital Backend API: https://www.axiovital.com...
curl.exe -s https://www.axiovital.com/health 2>nul | findstr /i "Healthy" >nul
if not errorlevel 1 (
    echo   Backend API is already running and Healthy!
    goto launch_desktop
)

echo   Starting AxioVital Backend API...
start "AxioVital Backend API" /min cmd /c "cd /d "%~dp0Native_Backend" && set "PATH=%LOCALAPPDATA%\Microsoft\dotnet;%PATH%" && set "DOTNET_ROOT=%LOCALAPPDATA%\Microsoft\dotnet" && dotnet run --project AxioVital.Api --configuration Release --no-build"
echo   Backend API starting in background...
echo.

:: ---- Step 3: Wait for backend readiness ----
echo [3/4] Waiting for backend to become healthy...
set RETRIES=0
:wait_loop
if %RETRIES% GEQ 30 (
    echo   [WARN] Backend did not respond within 30 seconds.
    echo   The desktop app will start anyway.
    goto launch_desktop
)
ping -n 2 127.0.0.1 >nul
curl.exe -s https://www.axiovital.com/health 2>nul | findstr /i "Healthy" >nul
if errorlevel 1 (
    set /a RETRIES+=1
    goto wait_loop
)
echo   Backend is healthy and ready!
echo.

:: ---- Step 4: Launch Desktop Application ----
:launch_desktop
echo [4/4] Launching AxioVital Desktop...

:: Unblock SmartScreen on first run
powershell -NoProfile -ExecutionPolicy Bypass -Command "Get-ChildItem -Path '%~dp0Native_Desktop\AxioVital.Desktop\bin\publish' -Recurse | Unblock-File" 2>nul

:: Launch via explorer to ensure active interactive desktop session
explorer.exe "%~dp0Native_Desktop\AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe"

ping -n 3 127.0.0.1 >nul

echo.
echo ============================================================
echo   AxioVital Native System is running!
echo.
echo   Backend API:    https://www.axiovital.com
echo   Swagger UI:     https://www.axiovital.com/swagger
echo   Desktop App:    AxioVital.Desktop.exe (WinUI 3)
echo.
echo   Press any key to stop all processes and exit...
echo ============================================================
pause >nul

:: Cleanup
taskkill /f /im "AxioVital.Desktop.exe" 2>nul
taskkill /f /im "dotnet.exe" /fi "WINDOWTITLE eq AxioVital Backend API" 2>nul
echo System stopped.
