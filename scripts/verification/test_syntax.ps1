$scripts = @(
    "$PSScriptRoot\..\kiosk\enable_axiovital_kiosk.ps1",
    "$PSScriptRoot\..\kiosk\disable_axiovital_kiosk.ps1",
    "$PSScriptRoot\..\kiosk\enable_axiovital_protected_mode.ps1",
    "$PSScriptRoot\..\kiosk\disable_axiovital_protected_mode.ps1",
    "$PSScriptRoot\verify_axiovital_kiosk.ps1",
    "$PSScriptRoot\..\kiosk\AxioVitalSupervisor.ps1"
)

foreach ($s in $scripts) {
    $errs = $null
    [System.Management.Automation.Language.Parser]::ParseFile((Resolve-Path $s), [ref]$null, [ref]$errs) | Out-Null
    if ($errs) {
        Write-Host "$s : ERRORS FOUND" -ForegroundColor Red
        $errs | ForEach-Object { Write-Host "  Line $($_.Extent.StartLineNumber): $($_.Message)" -ForegroundColor Red }
    } else {
        Write-Host "$s : SYNTAX OK" -ForegroundColor Green
    }
}

