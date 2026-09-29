Set UAC = CreateObject("Shell.Application")
UAC.ShellExecute "powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File ""C:\Users\HP\AxiovitalNative\Native_Desktop\scripts\recovery\clean_all_restrictions.ps1""", "", "runas", 1
