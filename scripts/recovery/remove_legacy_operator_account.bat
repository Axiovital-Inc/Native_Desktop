@echo off
setlocal
echo ========================================================================
echo   AxioVital Native - Remove Obsolete AxioVital-Operator Account
echo ========================================================================
echo.
echo Checking permissions...
net session >nul 2>&1
if %errorLevel% == 0 (
    echo Running with Administrator privileges.
    echo Removing obsolete AxioVital-Operator local account...
    net user "AxioVital-Operator" /delete
    if %errorLevel% == 0 (
        echo.
        echo [SUCCESS] AxioVital-Operator account has been permanently removed.
        echo Control 04 (Architecture Compliance) will now PASS.
    ) else (
        echo.
        echo [INFO] Account could not be removed or does not exist.
    )
) else (
    echo Administrator privileges required. Requesting elevation...
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process cmd.exe -ArgumentList '/c \"\"%~f0\"\"' -Verb RunAs"
    exit /b
)
echo.
pause
