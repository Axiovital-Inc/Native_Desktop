<#
.SYNOPSIS
    Authoritative Master Build, Test, Publish, and Packaging Script for AxioVital Native Windows Desktop.
.DESCRIPTION
    Compiles the native modular solution Native_Desktop/AxioVital.sln, executes unit test suites,
    publishes self-contained single-file AxioVital.exe, and generates standalone installer AxioVital_Setup.exe.
#>

param(
    [string]$Configuration = "Release",
    [string]$RuntimeId = "win-x64",
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $scriptDir

# ==================== ARCHITECTURAL PRE-FLIGHT VALIDATION ====================
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  AxioVital Dual-Repository Pre-Flight Validation         " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Enforce that build runs strictly within Native_Desktop
$repoName = Split-Path -Leaf $scriptDir
if ($repoName -ne "Native_Desktop") {
    Write-Error "[ARCHITECTURAL VIOLATION] Script must reside inside 'Native_Desktop' repository root. Current folder: '$repoName'."
    exit 1
}

# 2. Check for prohibited root-level AxioVital.Native directory
$workspaceRoot = Split-Path -Parent $scriptDir
$prohibitedRootFolder = Join-Path $workspaceRoot "AxioVital.Native"
if (Test-Path $prohibitedRootFolder) {
    Write-Error @"
[ARCHITECTURAL VIOLATION DETECTED]
Prohibited directory '$prohibitedRootFolder' exists at the workspace root!
Per AxioVital Dual-Repository Architecture:
- Repository 1: Native_Backend
- Repository 2: Native_Desktop
All native desktop projects, solutions, and build operations must live strictly inside 'Native_Desktop'.
Please remove '$prohibitedRootFolder' before proceeding.
"@
    exit 1
}

$slnPath = Join-Path $scriptDir "AxioVital.sln"
$appCsproj = Join-Path $scriptDir "src\AxioVital.App\AxioVital.App.csproj"
$installerCsproj = Join-Path $scriptDir "Installer\AxioVital_Setup.csproj"
$publishDir = Join-Path $scriptDir "publish"
$distDir = Join-Path $scriptDir "dist"
$artifactsDir = Join-Path $scriptDir "artifacts"
$zipPath = Join-Path $scriptDir "Installer\AxioVitalPayload.zip"

# 3. Verify solution and project files resolve inside Native_Desktop
if (-not (Test-Path $slnPath)) {
    Write-Error "[ERROR] Authoritative solution '$slnPath' not found in Native_Desktop."
    exit 1
}
if (-not (Test-Path $appCsproj)) {
    Write-Error "[ERROR] Main application project '$appCsproj' not found in Native_Desktop\src\AxioVital.App."
    exit 1
}

Write-Host "Repository    : Native_Desktop (Authoritative Desktop Repo)" -ForegroundColor Green
Write-Host "Solution      : $slnPath" -ForegroundColor Gray
Write-Host "Configuration : $Configuration" -ForegroundColor Gray
Write-Host "Runtime ID    : $RuntimeId" -ForegroundColor Gray
Write-Host "Validation    : PASSED (No prohibited root directories found)" -ForegroundColor Green
Write-Host ""

# Stop any running instances to release file locks
Get-Process -Name "AxioVital*", "AxioVital_Setup*" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

# Step 1: Clean and Restore
Write-Host "[1/5] Restoring solution packages..." -ForegroundColor Yellow
dotnet restore $slnPath
if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed with exit code $LASTEXITCODE" }
Write-Host "      Restore complete." -ForegroundColor Green

# Step 2: Run Unit Tests
if (-not $SkipTests) {
    Write-Host "[2/5] Running automated verification test suites..." -ForegroundColor Yellow
    dotnet test $slnPath -c $Configuration --no-restore
    if ($LASTEXITCODE -ne 0) { throw "Unit tests failed with exit code $LASTEXITCODE" }
    Write-Host "      All tests passed successfully." -ForegroundColor Green
} else {
    Write-Host "[2/5] Skipping test execution (--SkipTests)" -ForegroundColor DarkGray
}

# Step 3: Publish Self-Contained Single-File Native Executable
Write-Host "[3/5] Publishing self-contained single-file AxioVital.exe..." -ForegroundColor Yellow
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
dotnet publish $appCsproj -c $Configuration -r $RuntimeId --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $publishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
Write-Host "      AxioVital.exe compiled and published." -ForegroundColor Green

# Include scripts in package
$scriptsDir = Join-Path $scriptDir "scripts"
if (Test-Path $scriptsDir) {
    Copy-Item $scriptsDir (Join-Path $publishDir "scripts") -Recurse -Force
}

# Step 4: Compress Distribution Payload
Write-Host "[4/5] Creating compressed payload package..." -ForegroundColor Yellow
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
$filesToZip = Get-ChildItem -Path $publishDir | Where-Object { $_.Extension -ne ".pdb" }
Compress-Archive -Path $filesToZip.FullName -DestinationPath $zipPath -Force
$zipMb = [math]::Round((Get-Item $zipPath).Length / 1MB, 2)
Write-Host "      Payload zip compressed ($zipMb MB)." -ForegroundColor Green

# Step 5: Build Standalone Installer AxioVital_Setup.exe
Write-Host "[5/5] Building standalone installer AxioVital_Setup.exe..." -ForegroundColor Yellow
if (-not (Test-Path $distDir)) { New-Item -ItemType Directory -Path $distDir -Force | Out-Null }
if (-not (Test-Path $artifactsDir)) { New-Item -ItemType Directory -Path $artifactsDir -Force | Out-Null }

dotnet publish $installerCsproj -c $Configuration -r $RuntimeId --self-contained true `
    -p:PublishSingleFile=true -o $distDir
if ($LASTEXITCODE -ne 0) { throw "Installer build failed with exit code $LASTEXITCODE" }

# Copy deliverables to dist, artifacts, and releases/windows-x64
$builtExe = Join-Path $publishDir "AxioVital.exe"
$distExe = Join-Path $distDir "AxioVital.exe"
$builtSetup = Join-Path $distDir "AxioVital_Setup.exe"

Copy-Item $builtExe $distExe -Force
Copy-Item $distExe (Join-Path $artifactsDir "AxioVital.exe") -Force
Copy-Item $builtSetup (Join-Path $artifactsDir "AxioVital_Setup.exe") -Force

# Stage Phase 13 Release Deliverables
$releaseDir = Join-Path $scriptDir "releases\windows-x64"
if (-not (Test-Path $releaseDir)) { New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null }

Copy-Item $distExe (Join-Path $releaseDir "AxioVital.exe") -Force
Copy-Item $builtSetup (Join-Path $releaseDir "AxioVital_Setup.exe") -Force

# Generate SHA256 checksums
$exeHash = (Get-FileHash -Path (Join-Path $releaseDir "AxioVital.exe") -Algorithm SHA256).Hash
$setupHash = (Get-FileHash -Path (Join-Path $releaseDir "AxioVital_Setup.exe") -Algorithm SHA256).Hash

$checksumContent = @"
$exeHash *AxioVital.exe
$setupHash *AxioVital_Setup.exe
"@
Set-Content -Path (Join-Path $releaseDir "SHA256SUMS.txt") -Value $checksumContent -Encoding UTF8

Write-Host ""
Write-Host "==========================================================" -ForegroundColor Green
Write-Host "  BUILD SUCCESSFUL - DELIVERABLES GENERATED               " -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Green
Write-Host "  Native Executable: $distDir\AxioVital.exe" -ForegroundColor Cyan
Write-Host "  Setup Installer:   $distDir\AxioVital_Setup.exe" -ForegroundColor Cyan
Write-Host "  Release Package  : $releaseDir\" -ForegroundColor Cyan
Write-Host "  SHA256 Checksums : $releaseDir\SHA256SUMS.txt" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Green

