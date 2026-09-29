Set UAC = CreateObject("Shell.Application")
UAC.ShellExecute "powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command ""Remove-LocalUser -Name 'AxioVital-Operator' -ErrorAction SilentlyContinue""", "", "runas", 1
