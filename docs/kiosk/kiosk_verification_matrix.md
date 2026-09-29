# AxioVital Kiosk Verification Matrix

## Architecture: Existing Session Shell Replacement

| # | Category | Control | Method | Pass Criteria |
|---|----------|---------|--------|---------------|
| 01 | OS Baseline | Windows Version Detected | WMI Query | OS caption not null |
| 02 | OS Baseline | Edition Capability Evaluated | Registry Read | EditionID resolved |
| 03 | Architecture | Operator Account Exists (Pre-Existing) | Get-LocalUser | Account found (NOT created by AxioVital) |
| 04 | Architecture | No Separate AxioVital User Created | Get-LocalUser | "AxioVital-Operator" does NOT exist |
| 05 | Architecture | Administrator Separation | Group Check | Non-operator admin exists |
| 06 | Configuration | Kiosk Config File Present | File Exists | kiosk-config.json found |
| 07 | Configuration | Architecture = ExistingSession | JSON Parse | Field matches expected value |
| 08 | Shell | Explorer Replaced by AxioVital | WESL / Registry | Shell points to AxioVital Supervisor |
| 09 | Binaries | Desktop Executable Found | File Exists | AxioVital.Desktop.exe found |
| 10 | Binaries | Backend Executable Found | File Exists | AxioVital.Api.exe found |
| 11 | Binaries | Supervisor Script Deployed | File Exists | AxioVitalSupervisor.ps1 found |
| 12 | Policy | Task Manager Disabled | Registry | DisableTaskMgr = 1 |
| 13 | Policy | Run Dialog Disabled | Registry | NoRun = 1 |
| 14 | Policy | Control Panel Blocked | Registry | NoControlPanel = 1 |
| 15 | Policy | Windows Key Suppressed | Registry | NoWinKeys = 1 |
| 16 | Policy | Context Menus Suppressed | Registry | NoViewContextMenu = 1 |
| 17 | Policy | Application Allowlist Active | Registry | RestrictRun = 1 |
| 18 | Policy | CMD Prompt Disabled | Registry | DisableCMD = 1 |
| 19 | Policy | USB Execution Blocked | Registry | Deny_Execute = 1 |
| 20 | SAS Screen | Fast User Switching Hidden | Registry | HideFastUserSwitching = 1 |
| 21 | SAS Screen | Lock Workstation Disabled | Registry | DisableLockWorkstation = 1 |
| 22 | SAS Screen | Sign Out Disabled | Registry | NoClose = 1 |
| 23 | App Barrier | Keyboard Hook Active | Code Analysis | WH_KEYBOARD_LL with VK constants |
| 24 | App Barrier | Fullscreen Borderless | Code Analysis | AppWindowPresenterKind.FullScreen |
| 25 | Maintenance | Protected Console | Code Analysis | ToggleMaintenanceConsole + VK_M |
| 26 | Recovery | Watchdog Task Registered | Scheduled Task | AxioVitalKioskWatchdog exists |
| 27 | Backend | API Reachable | HTTP Request | /health returns 200 |
| 28 | Auditing | Lifecycle Log Active | File Exists | kiosk-lifecycle.log found |
| 29 | Recovery | Backup Available | File Count | .reg backup files present |
| 30 | Recovery | Rollback Script Available | File Exists | scripts/kiosk/disable_axiovital_kiosk.ps1 found |
| 31 | Hardware | TPM Present | Get-Tpm / PnP | TPM module detected |
| 32 | Hardware | Secure Boot Active | UEFI Check | SecureBoot enabled |

## Key Design Constraints

### What This Architecture Does:
- Uses the **existing** designated Windows operator account
- Replaces Explorer.exe with AxioVital Supervisor as the shell
- Applies per-user registry policies to lock down the session
- Configures SAS screen policies to minimize escape options
- Uses WESL Shell Launcher v2 on Enterprise/IoT (falls back to Winlogon override)
- Uses WEKF Keyboard Filter on Enterprise/IoT (falls back to WH_KEYBOARD_LL hook)

### What This Architecture Does NOT Do:
- ❌ Create a new Windows user account
- ❌ Require user switching
- ❌ Create a second desktop / virtual desktop
- ❌ Run AxioVital on top of Explorer
- ❌ Use Startup folder, Task Scheduler, or Run keys to auto-launch
- ❌ Claim Ctrl+Alt+Delete can be fully intercepted
- ❌ Implement a fake Ctrl+Alt+Delete handler

### Known Limitations (Explicitly Reported):
- Ctrl+Alt+Delete SAS screen is controlled by Windows and cannot be fully customized on Home/Pro
- WH_KEYBOARD_LL hooks can be bypassed if another process installs a higher-priority hook
- On Windows Home/Pro, some policy registry keys may not be enforced
- Full kiosk lockdown (WESL + WEKF + Group Policy) requires Enterprise/Education/IoT edition
