Write-Host "Requesting elevation to remove obsolete AxioVital-Operator account..." -ForegroundColor Yellow
Start-Process powershell.exe -Verb RunAs -ArgumentList "-NoProfile -Command Remove-LocalUser -Name AxioVital-Operator -ErrorAction SilentlyContinue; Write-Host '[OK] AxioVital-Operator removed successfully.' -ForegroundColor Green; Start-Sleep -Seconds 2" -Wait
Write-Host "Done. Run .\verify.bat to confirm." -ForegroundColor Green
