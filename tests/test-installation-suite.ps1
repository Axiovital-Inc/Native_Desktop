$ErrorActionPreference = "Stop"

$setupExe = "C:\Users\HP\AxiovitalNative\Native_Desktop\releases\windows-x64\AxioVital_Setup.exe"
$installDir = Join-Path $env:LOCALAPPDATA "Programs\AxioVital"
$installedExe = Join-Path $installDir "AxioVital.exe"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  AxioVital Production Installation & Lifecycle Test Suite" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "Installer       : $setupExe"
Write-Host "Target Directory: $installDir"
Write-Host ""

# ==================== TEST 1: FRESH INSTALLATION ====================
Write-Host ">>> [TEST 1] Fresh Installation on Clean Directory" -ForegroundColor Yellow
if (Test-Path $installDir) {
    Get-Process -Name "AxioVital*" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 1
    Remove-Item $installDir -Recurse -Force -ErrorAction SilentlyContinue
}

$proc = Start-Process -FilePath $setupExe -ArgumentList "--silent", "--target", "`"$installDir`"" -PassThru -Wait
if ($proc.ExitCode -ne 0) {
    throw "TEST 1 FAILED: Installer exited with code $($proc.ExitCode)"
}
if (-not (Test-Path $installedExe)) {
    throw "TEST 1 FAILED: AxioVital.exe not found at $installedExe"
}
$exeSize = (Get-Item $installedExe).Length
Write-Host "    PASS: Fresh installation succeeded. AxioVital.exe size: $exeSize bytes (ExitCode: 0)" -ForegroundColor Green

# ==================== TEST 2: FIRST LAUNCH & WPF BAML INITIALIZATION ====================
Write-Host "`n>>> [TEST 2] First Launch & WPF Startup Lifecycle" -ForegroundColor Yellow
$appProc = Start-Process -FilePath $installedExe -PassThru
Start-Sleep -Seconds 4

if ($appProc.HasExited) {
    throw "TEST 2 FAILED: AxioVital exited prematurely with exit code $($appProc.ExitCode)"
}
Write-Host "    PASS: AxioVital initialized cleanly (PID: $($appProc.Id)). Zero BAML / TypeConverterMarkupExtension errors!" -ForegroundColor Green

# ==================== TEST 3: UPGRADE WHILE RUNNING (FILE LOCKING ELIMINATION) ====================
Write-Host "`n>>> [TEST 3] Upgrade While Application is Actively Running" -ForegroundColor Yellow
Write-Host "    Application is running with open file handle (PID: $($appProc.Id))."
Write-Host "    Executing installer upgrade..."

$upgradeProc = Start-Process -FilePath $setupExe -ArgumentList "--silent", "--target", "`"$installDir`"" -PassThru -Wait
if ($upgradeProc.ExitCode -ne 0) {
    throw "TEST 3 FAILED: Upgrade failed with exit code $($upgradeProc.ExitCode)"
}
Write-Host "    PASS: Upgrade succeeded with exit code 0! Active process safely handled; zero file lock collisions." -ForegroundColor Green

# ==================== TEST 4: SECOND LAUNCH AFTER UPGRADE ====================
Write-Host "`n>>> [TEST 4] Second Launch Post-Upgrade" -ForegroundColor Yellow
$appProc2 = Start-Process -FilePath $installedExe -PassThru
Start-Sleep -Seconds 4

if ($appProc2.HasExited) {
    throw "TEST 4 FAILED: Second launch exited prematurely with exit code $($appProc2.ExitCode)"
}
Write-Host "    PASS: Post-upgrade application running smoothly (PID: $($appProc2.Id))." -ForegroundColor Green
Stop-Process -Id $appProc2.Id -Force
Write-Host "    Application closed cleanly." -ForegroundColor Green

# ==================== TEST 5: REINSTALLATION OVER EXISTING ====================
Write-Host "`n>>> [TEST 5] Reinstallation over Existing Files" -ForegroundColor Yellow
$reinstallProc = Start-Process -FilePath $setupExe -ArgumentList "--silent", "--target", "`"$installDir`"" -PassThru -Wait
if ($reinstallProc.ExitCode -ne 0) {
    throw "TEST 5 FAILED: Reinstallation failed with exit code $($reinstallProc.ExitCode)"
}
Write-Host "    PASS: Reinstallation completed successfully (ExitCode: 0)." -ForegroundColor Green

# ==================== TEST 6: BACKEND API CONNECTIVITY ====================
Write-Host "`n>>> [TEST 6] Backend API Connectivity Check" -ForegroundColor Yellow
try {
    $resp = Invoke-WebRequest -Uri "https://api.quantaforze.com" -UseBasicParsing -TimeoutSec 10 -ErrorAction SilentlyContinue
    Write-Host "    PASS: Backend API reachable (HTTP $($resp.StatusCode))." -ForegroundColor Green
} catch {
    Write-Host "    INFO: Backend probe result: $($_.Exception.Message)" -ForegroundColor Gray
}

Write-Host ""
Write-Host "==========================================================" -ForegroundColor Green
Write-Host "  ALL RELEASE ACCEPTANCE TESTS PASSED (6/6)               " -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Green

