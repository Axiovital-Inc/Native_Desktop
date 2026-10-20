<#
.SYNOPSIS
    AxioVital Desktop Production Packaging Script for WinUI 3
.DESCRIPTION
    Configures the desktop client to point to the production AWS ALB endpoint,
    builds the Release binary for x64/ARM64, and packages the desktop installer.
.PARAMETER ApiUrl
    The HTTPS/HTTP endpoint URL of the deployed AWS Application Load Balancer.
.PARAMETER Platform
    Target architecture (x64, arm64). Default: x64.
#>

param(
    [Parameter(Mandatory=$false)]
    [string]$ApiUrl = "https://www.quantaforze.com",

    [Parameter(Mandatory=$false)]
    [string]$Platform = "x64"
)

$ErrorActionPreference = "Stop"

# Ensure dotnet SDK is accessible
if (Test-Path "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe") {
    $env:DOTNET_ROOT = "$env:LOCALAPPDATA\Microsoft\dotnet"
    $env:PATH = "$env:LOCALAPPDATA\Microsoft\dotnet;$env:PATH"
}

Write-Host "========================================================================" -ForegroundColor Cyan
Write-Host "AxioVital Desktop Production Packaging Pipeline" -ForegroundColor Cyan
Write-Host "Target API Endpoint: $ApiUrl | Architecture: $Platform" -ForegroundColor Cyan
Write-Host "========================================================================" -ForegroundColor Cyan

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$ProjectRoot = Split-Path -Parent $ScriptDir
$DesktopDir = Join-Path $ProjectRoot "AxioVital.Desktop"
$AppSettingsPath = Join-Path $DesktopDir "appsettings.json"
$AppSettingsProdPath = Join-Path $DesktopDir "appsettings.Production.json"

# Step 1: Update appsettings.Production.json with Production API URL
Write-Host "--> [1/4] Updating Desktop client production appsettings..." -ForegroundColor Yellow
$ProdConfig = @{
    Logging = @{
        LogLevel = @{
            Default = "Warning"
            Microsoft = "Error"
            AxioVital = "Information"
        }
    }
    Api = @{
        BaseUrl = $ApiUrl
        TimeoutSeconds = 30
        RetryCount = 3
    }
    Kiosk = @{
        Enabled = $false
        AutoRestartOnCrash = $true
        LockdownTitleBar = $true
        DedicatedKioskUser = "AxioVitalKiosk"
    }
} | ConvertTo-Json -Depth 5

Set-Content -Path $AppSettingsProdPath -Value $ProdConfig -Encoding UTF8

# Step 2: Restore Dependencies
Write-Host "--> [2/4] Restoring NuGet Packages..." -ForegroundColor Yellow
dotnet restore "$DesktopDir\AxioVital.Desktop.csproj" -r "win-$Platform"

# Step 3: Build & Publish Release Package
Write-Host "--> [3/4] Compiling WinUI 3 Desktop Application (Release)..." -ForegroundColor Yellow
$OutputDir = Join-Path $ProjectRoot "dist\desktop-production-$Platform"

dotnet publish "$DesktopDir\AxioVital.Desktop.csproj" `
    -c Release `
    -r "win-$Platform" `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:EnableCompressionInSingleFile=true `
    -o $OutputDir

# Copy configuration files alongside executable for explicit runtime settings
Copy-Item $AppSettingsPath $OutputDir -Force
Copy-Item $AppSettingsProdPath $OutputDir -Force

# Step 4: Verify Executable Output
$ExePath = Join-Path $OutputDir "AxioVital.Desktop.exe"
if (Test-Path $ExePath) {
    Write-Host "========================================================================" -ForegroundColor Green
    Write-Host "Desktop packaging complete! Executable generated at:" -ForegroundColor Green
    Write-Host "$ExePath" -ForegroundColor White
    Write-Host "========================================================================" -ForegroundColor Green
} else {
    Write-Error "Packaging failed: Executable not found at $ExePath"
}
