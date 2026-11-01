<#
.SYNOPSIS
    AxioVital Native Protected Operator Session Supervisor.
.DESCRIPTION
    Orchestrates the protected Windows operator environment for AxioVital Native.
    This script IS the shell for the operator session — it replaces Explorer.exe.

    Architecture: Existing Session Shell Replacement
    - Explorer DOES NOT run. This script IS the shell process.
    - When this script exits, the operator session has no shell (Windows handles this
      based on the configured exit behavior: restart shell or log off).

    Responsibilities:
    1. Ensures environment variables (DOTNET_ROOT, PATH) are properly configured.
    2. Starts the AxioVital Native Backend (AxioVital.Api.exe) and verifies health.
    3. Launches AxioVital Native Desktop in borderless fullscreen kiosk mode (--kiosk).
    4. Supervises the desktop process lifecycle with crash recovery.
    5. Never terminates voluntarily — if the desktop exits cleanly (code 0),
       re-enters hold mode to prevent the session from going shell-less.
#>

[CmdletBinding()]
param(
    [string]$DesktopPath = "",
    [string]$BackendPath = "",
    [string]$ApiUrl = "https://api.quantaforze.com",
    [string]$KioskDataDir = "C:\ProgramData\AxioVital\Kiosk"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Continue"

# ─────────────────────────────────────────────────────────────────────────────
# 1. Logging Initialization
# ─────────────────────────────────────────────────────────────────────────────

$logDir = Join-Path $KioskDataDir "logs"
if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
}

$LifecycleLogFile = Join-Path $logDir "kiosk-lifecycle.log"

function Write-SupervisorLog {
    param(
        [Parameter(Mandatory=$true)]
        [string]$Event,
        [Parameter(Mandatory=$true)]
        [string]$Message
    )

    $timestamp = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    $entry = "[$timestamp] [$Event] $Message"
    Add-Content -Path $LifecycleLogFile -Value $entry -Encoding UTF8
    Write-Host $entry -ForegroundColor Cyan
}

Write-SupervisorLog -Event "SupervisorStarted" -Message "AxioVital Supervisor initialized. Session user: $($env:USERNAME). Architecture: Existing Session Shell Replacement. Explorer.exe is NOT running — this process IS the shell."

# ─────────────────────────────────────────────────────────────────────────────
# 2. Path Discovery
# ─────────────────────────────────────────────────────────────────────────────

$scriptDir = $PSScriptRoot
$repoRoot = (Get-Item $scriptDir).Parent.Parent.FullName

# Try to read from saved kiosk config first
$configFile = Join-Path $KioskDataDir "kiosk-config.json"
if ((Test-Path $configFile) -and [string]::IsNullOrWhiteSpace($DesktopPath)) {
    try {
        $config = Get-Content $configFile -Raw | ConvertFrom-Json
        if (-not [string]::IsNullOrWhiteSpace($config.DesktopExePath) -and (Test-Path $config.DesktopExePath)) {
            $DesktopPath = $config.DesktopExePath
        }
        if (-not [string]::IsNullOrWhiteSpace($config.BackendExePath) -and (Test-Path $config.BackendExePath)) {
            $BackendPath = $config.BackendExePath
        }
        Write-SupervisorLog -Event "ConfigLoaded" -Message "Paths loaded from kiosk-config.json."
    } catch {
        Write-SupervisorLog -Event "ConfigWarning" -Message "Could not parse kiosk-config.json: $_"
    }
}

if ([string]::IsNullOrWhiteSpace($DesktopPath)) {
    $desktopCandidates = @(
        "C:\Program Files\AxioVital\AxioVital.Desktop\AxioVital.Desktop.exe",
        (Join-Path $repoRoot "AxioVital.Desktop\bin\publish\AxioVital.Desktop.exe"),
        (Join-Path $repoRoot "AxioVital.Desktop\bin\Release\net9.0-windows10.0.19041.0\win-x64\AxioVital.Desktop.exe")
    )
    foreach ($c in $desktopCandidates) {
        if (Test-Path $c) {
            $DesktopPath = $c
            break
        }
    }
}

if ([string]::IsNullOrWhiteSpace($BackendPath)) {
    $backendCandidates = @(
        "C:\Program Files\AxioVital\AxioVital.Backend\AxioVital.Api.exe",
        (Join-Path (Get-Item $repoRoot).Parent.FullName "Native_Backend\AxioVital.Api\bin\Release\net9.0\AxioVital.Api.exe")
    )
    foreach ($c in $backendCandidates) {
        if (Test-Path $c) {
            $BackendPath = $c
            break
        }
    }
}

# Ensure .NET Root is configured for framework-dependent processes
$dotnetRootCandidates = @(
    "$env:LOCALAPPDATA\Microsoft\dotnet",
    "C:\Program Files\dotnet"
)
foreach ($d in $dotnetRootCandidates) {
    if (Test-Path (Join-Path $d "dotnet.exe")) {
        $env:DOTNET_ROOT = $d
        $env:PATH = "$d;$env:PATH"
        break
    }
}

Write-SupervisorLog -Event "DiagnosticCheck" -Message "DesktopPath: $DesktopPath | BackendPath: $BackendPath | DOTNET_ROOT: $env:DOTNET_ROOT"

# ─────────────────────────────────────────────────────────────────────────────
# 3. Backend Verification & Startup
# ─────────────────────────────────────────────────────────────────────────────

function Test-BackendAvailable {
    param([string]$Url)
    try {
        $swaggerUrl = "$Url/swagger/v1/swagger.json"
        $res = Invoke-WebRequest -Uri $swaggerUrl -UseBasicParsing -TimeoutSec 2 -ErrorAction Stop
        return ($res.StatusCode -eq 200)
    }
    catch {
        try {
            $healthUrl = "$Url/health"
            $res = Invoke-WebRequest -Uri $healthUrl -UseBasicParsing -TimeoutSec 2 -ErrorAction Stop
            return ($res.StatusCode -eq 200)
        }
        catch {
            return $false
        }
    }
}

function Start-BackendService {
    if (Test-BackendAvailable -Url $ApiUrl) {
        Write-SupervisorLog -Event "BackendAvailable" -Message "Native Backend API is already running on $ApiUrl."
        return $true
    }

    if (-not (Test-Path $BackendPath)) {
        Write-SupervisorLog -Event "BackendFailure" -Message "Native Backend executable not found at '$BackendPath'."
        return $false
    }

    Write-SupervisorLog -Event "BackendStarting" -Message "Starting Native Backend from '$BackendPath'..."

    $backendDir = Split-Path -Parent $BackendPath
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $BackendPath
    $psi.Arguments = "--urls $ApiUrl"
    $psi.WorkingDirectory = $backendDir
    $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
    $psi.CreateNoWindow = $true
    $psi.UseShellExecute = $false
    if ($env:DOTNET_ROOT) {
        $psi.EnvironmentVariables["DOTNET_ROOT"] = $env:DOTNET_ROOT
    }

    try {
        $backendProc = [System.Diagnostics.Process]::Start($psi)
        Write-SupervisorLog -Event "BackendStarted" -Message "Backend process launched (PID: $($backendProc.Id)). Waiting for readiness..."

        $retries = 0
        $maxRetries = 20 # 10 seconds total
        while ($retries -lt $maxRetries) {
            Start-Sleep -Milliseconds 500
            if (Test-BackendAvailable -Url $ApiUrl) {
                Write-SupervisorLog -Event "BackendAvailable" -Message "Native Backend is verified and ready on $ApiUrl."
                return $true
            }
            $retries++
        }

        Write-SupervisorLog -Event "BackendFailure" -Message "Native Backend did not become healthy within 10 seconds. Continuing to desktop launch."
        return $false
    }
    catch {
        Write-SupervisorLog -Event "BackendFailure" -Message "Failed to launch backend process: $_"
        return $false
    }
}

# Start backend before launching desktop
Start-BackendService | Out-Null

# ─────────────────────────────────────────────────────────────────────────────
# 4. Supervised Desktop Execution Loop
# ─────────────────────────────────────────────────────────────────────────────

if (-not (Test-Path $DesktopPath)) {
    Write-SupervisorLog -Event "ConfigurationError" -Message "Desktop binary does not exist at '$DesktopPath'. Supervisor entering hold mode."

    # In shell replacement mode, we MUST NOT exit — if we do, the session loses its shell.
    # Enter infinite hold until an administrator intervenes.
    while ($true) {
        Start-Sleep -Seconds 30
        Write-SupervisorLog -Event "HoldMode" -Message "Supervisor holding session open. Desktop binary missing. Waiting for administrator intervention."

        # Re-check in case admin copies the binary
        if (Test-Path $DesktopPath) {
            Write-SupervisorLog -Event "BinaryRestored" -Message "Desktop binary detected. Resuming normal operation."
            break
        }
    }
}

$crashHistory = [System.Collections.Generic.List[datetime]]::new()

# Main supervision loop — runs indefinitely as the shell process
while ($true) {
    Write-SupervisorLog -Event "AxioVitalStarted" -Message "Launching AxioVital Native Desktop ($DesktopPath --kiosk)..."

    $desktopDir = Split-Path -Parent $DesktopPath
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $DesktopPath
    $psi.Arguments = "--kiosk"
    $psi.WorkingDirectory = $desktopDir
    $psi.UseShellExecute = $false

    $desktopProc = $null
    try {
        $desktopProc = [System.Diagnostics.Process]::Start($psi)
        Write-SupervisorLog -Event "AxioVitalRunning" -Message "AxioVital Native Desktop is active (PID: $($desktopProc.Id))."
    }
    catch {
        Write-SupervisorLog -Event "ConfigurationError" -Message "Failed to launch AxioVital Desktop: $_"
        Start-Sleep -Seconds 5
        continue
    }

    # Wait for the desktop application to terminate
    $desktopProc.WaitForExit()
    $exitCode = $desktopProc.ExitCode

    Write-SupervisorLog -Event "AxioVitalExited" -Message "AxioVital Native Desktop exited (ExitCode: $exitCode)."

    if ($exitCode -eq 0) {
        # Check if Kiosk Mode has been disabled (kiosk-config.json removed or archived)
        $kioskConfigFile = Join-Path $KioskDataDir "kiosk-config.json"
        if (-not (Test-Path $kioskConfigFile)) {
            Write-SupervisorLog -Event "KioskExitAuthorized" -Message "Kiosk mode disabled by authorized administrator. Restoring Explorer and exiting supervisor."
            # Ensure Explorer.exe is running
            if (-not (Get-Process explorer -ErrorAction SilentlyContinue)) {
                Start-Process "explorer.exe"
            }
            break
        }

        # Otherwise, clean exit in active kiosk mode triggers restart
        Write-SupervisorLog -Event "AxioVitalRestarted" -Message "Clean exit detected while kiosk mode active. Restarting AxioVital Desktop."
        Start-Sleep -Seconds 2
    }
    else {
        # Abnormal termination or crash
        Write-SupervisorLog -Event "AbnormalTermination" -Message "Unexpected termination (ExitCode: $exitCode). Initiating crash recovery."

        # Prune crash history older than 60 seconds
        $now = Get-Date
        $cutoff = $now.AddSeconds(-60)
        $recentCrashes = $crashHistory | Where-Object { $_ -gt $cutoff }
        $crashHistory.Clear()
        foreach ($c in $recentCrashes) { $crashHistory.Add($c) }
        $crashHistory.Add($now)

        # Anti-spinloop guard: if more than 5 crashes within 60 seconds, throttle
        if ($crashHistory.Count -gt 5) {
            $recentCount = $crashHistory.Count
            Write-SupervisorLog -Event "CrashThrottle" -Message "Rapid crash frequency detected ($recentCount crashes in 60s). Throttling for 10 seconds."
            Start-Sleep -Seconds 10
        }
        else {
            Start-Sleep -Seconds 1
        }

        # Check backend availability prior to relaunch
        if (-not (Test-BackendAvailable -Url $ApiUrl)) {
            Write-SupervisorLog -Event "BackendFailure" -Message "Backend offline during crash recovery; attempting restart..."
            Start-BackendService | Out-Null
        }

        Write-SupervisorLog -Event "AxioVitalRestarted" -Message "Supervisor relaunching AxioVital Native Desktop..."
    }
}

# When supervisor loop breaks (kiosk disabled by password)
Write-SupervisorLog -Event "SupervisorExit" -Message "Supervisor terminating cleanly as kiosk mode has been disabled."

