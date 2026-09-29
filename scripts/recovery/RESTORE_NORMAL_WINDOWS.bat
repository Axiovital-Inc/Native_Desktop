@echo off
setlocal
title Restore Windows Normal System Policies
color 0A

echo ============================================================
echo   AXIOVITAL - RESTORE NORMAL WINDOWS SYSTEM POLICIES
echo ============================================================
echo.

:: Check for Administrator elevation
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo [INFO] Requesting Administrator permission to clean system restrictions...
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)

echo [1/5] Removing user registry restrictions (NoRun, NoClose, RestrictRun, DisableCMD)...
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" /f >nul 2>&1
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Policies\System" /f >nul 2>&1
reg delete "HKCU\Software\Policies\Microsoft\Windows\System" /v DisableCMD /f >nul 2>&1
reg delete "HKCU\Software\Policies\Microsoft\Windows\RemovableStorageDevices" /f >nul 2>&1
reg delete "HKCU\Software\Microsoft\Windows NT\CurrentVersion\Winlogon" /v Shell /f >nul 2>&1

echo [2/5] Cleaning SID hive directly (S-1-5-21-1932743869-2274381000-3645575563-1001)...
reg delete "HKU\S-1-5-21-1932743869-2274381000-3645575563-1001\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" /f >nul 2>&1
reg delete "HKU\S-1-5-21-1932743869-2274381000-3645575563-1001\Software\Microsoft\Windows\CurrentVersion\Policies\System" /f >nul 2>&1
reg delete "HKU\S-1-5-21-1932743869-2274381000-3645575563-1001\Software\Policies\Microsoft\Windows\System" /v DisableCMD /f >nul 2>&1
reg delete "HKU\S-1-5-21-1932743869-2274381000-3645575563-1001\Software\Policies\Microsoft\Windows\RemovableStorageDevices" /f >nul 2>&1
reg delete "HKU\S-1-5-21-1932743869-2274381000-3645575563-1001\Software\Microsoft\Windows NT\CurrentVersion\Winlogon" /v Shell /f >nul 2>&1

echo [3/5] Restoring Machine policies (Task Manager, Fast User Switching, Explorer)...
reg delete "HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" /v NoClose /f >nul 2>&1
reg delete "HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" /v NoRun /f >nul 2>&1
reg delete "HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer" /v RestrictRun /f >nul 2>&1
reg delete "HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\System" /v DisableTaskMgr /f >nul 2>&1
reg add "HKLM\Software\Microsoft\Windows\CurrentVersion\Policies\System" /v HideFastUserSwitching /t REG_DWORD /d 0 /f >nul 2>&1
reg add "HKLM\Software\Microsoft\Windows NT\CurrentVersion\Winlogon" /v Shell /t REG_SZ /d "explorer.exe" /f >nul 2>&1

echo [4/5] Deactivating Kiosk supervisor config...
if exist "C:\ProgramData\AxioVital\Kiosk\kiosk-config.json" (
    del /f /q "C:\ProgramData\AxioVital\Kiosk\kiosk-config.json" >nul 2>&1
)

echo [5/5] Refreshing Windows Explorer shell...
taskkill /f /im explorer.exe >nul 2>&1
start explorer.exe

echo.
echo ============================================================
echo   [SUCCESS] All restrictions removed!
echo   - Power button restored (NoClose deleted)
echo   - Run dialog restored (NoRun deleted)
echo   - Application execution restored (RestrictRun deleted)
echo   - Command prompt restored (DisableCMD deleted)
echo   - Standard Windows shell restored (explorer.exe)
echo ============================================================
echo.
pause
