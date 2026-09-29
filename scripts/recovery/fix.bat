@echo off
echo Requesting administrator permission to remove AxioVital-Operator...
wscript.exe "%~dp0..\elevation\elevate_delete.vbs"
echo.
echo Please click [Yes] on the Windows prompt on your screen.
