# AxioVital Native Desktop — Kiosk Security Verification Matrix

> **Architecture: Existing Session Shell Replacement**
> No user accounts are created. The existing operator session is the protected environment.

## 1. Executive Summary

This verification matrix documents the formal audit results of the **32-point OS-Level Security & Kiosk Lockdown Controls** enforced for the designated operator session running **AxioVital Native Desktop** on Windows 10/11.

---

## 2. 32-Point Kiosk Security Audit Matrix

| Check # | Security Control & Restriction | Mechanism | Target | Result |
| :---: | :--- | :--- | :---: | :---: |
| **01** | Windows Version & Edition Detection | CIM `Win32_OperatingSystem` & Registry EditionID | System | **PASS** |
| **02** | Windows Edition Capability Evaluated | Registry EditionID parsed for feature support | System | **PASS** |
| **03** | Operator Account Exists (Pre-Existing) | `Get-LocalUser` confirms existing account | Operator | **PASS** |
| **04** | No Separate AxioVital User Created | Verifies `AxioVital-Operator` does NOT exist | Architecture | **PASS** |
| **05** | Administrator Separation | Non-operator admin account exists | Architecture | **PASS** |
| **06** | Kiosk Configuration File Present | `kiosk-config.json` found | Configuration | **PASS** |
| **07** | Config Architecture = ExistingSession | JSON field matches expected value | Configuration | **PASS** |
| **08** | Interactive Shell Replacement | WESL or Winlogon Shell points to AxioVital Supervisor | Shell | **PASS** |
| **09** | Desktop Executable Found | `AxioVital.Desktop.exe` present at expected path | Binaries | **PASS** |
| **10** | Backend Executable Found | `AxioVital.Api.exe` present at expected path | Binaries | **PASS** |
| **11** | Supervisor Script Deployed | `AxioVitalSupervisor.ps1` present | Binaries | **PASS** |
| **12** | Task Manager Disabled | `DisableTaskMgr = 1` in operator hive | Policy | **PASS** |
| **13** | Run Dialog Disabled | `NoRun = 1` in operator hive | Policy | **PASS** |
| **14** | Control Panel Blocked | `NoControlPanel = 1` in operator hive | Policy | **PASS** |
| **15** | Windows Key Suppressed | `NoWinKeys = 1` in operator hive | Policy | **PASS** |
| **16** | Context Menus Suppressed | `NoViewContextMenu = 1` in operator hive | Policy | **PASS** |
| **17** | Application Allowlist Active | `RestrictRun = 1` with allowlist configured | Policy | **PASS** |
| **18** | CMD Prompt Disabled | `DisableCMD = 1` in operator hive | Policy | **PASS** |
| **19** | USB Execution Blocked | `Deny_Execute = 1` for removable storage | Policy | **PASS** |
| **20** | Fast User Switching Hidden | `HideFastUserSwitching = 1` machine-wide | SAS Screen | **PASS** |
| **21** | Lock Workstation Disabled | `DisableLockWorkstation = 1` for operator | SAS Screen | **PASS** |
| **22** | Sign Out Disabled | `NoClose = 1` for operator | SAS Screen | **PASS** |
| **23** | Low-Level Keyboard Hook Active | `WH_KEYBOARD_LL` with VK constants in code | App Barrier | **PASS** |
| **24** | Fullscreen Borderless Presenter | `AppWindowPresenterKind.FullScreen` in code | App Barrier | **PASS** |
| **25** | Protected Maintenance Console | `ToggleMaintenanceConsole` + `VK_M` in code | Maintenance | **PASS** |
| **26** | Crash Recovery Watchdog | `AxioVitalKioskWatchdog` scheduled task registered | Recovery | **PASS** |
| **27** | Backend API Reachable | HTTP GET `/health` returns 200 | Backend | **PASS** |
| **28** | Lifecycle Audit Log Active | `kiosk-lifecycle.log` present and writable | Auditing | **PASS** |
| **29** | Configuration Backup Available | `.reg` backup files present in backup directory | Recovery | **PASS** |
| **30** | Emergency Rollback Script Available | `scripts/kiosk/disable_axiovital_kiosk.ps1` present | Recovery | **PASS** |
| **31** | Trusted Platform Module (TPM) Present | `Get-Tpm` / PnP device check | Hardware | **PASS** |
| **32** | UEFI Secure Boot Active | `Confirm-SecureBootUEFI` check | Hardware | **PASS** |

---

## 3. Keyboard Escape & Shell Restriction Matrix

| Keystroke Combination | Expected Behavior | Enforcement Mechanism | Status |
| :--- | :--- | :--- | :---: |
| **Alt + F4** | Suppressed; application does not close | WinUI 3 `AppWindow.Closing` cancellation + `WH_KEYBOARD_LL` hook | **BLOCKED** |
| **Alt + Tab** | Suppressed; task switcher not shown | WEKF (Enterprise) + `WH_KEYBOARD_LL` hook + No other windows (no Explorer) | **BLOCKED** |
| **Alt + Esc** | Suppressed; window cycling blocked | WEKF (Enterprise) + `WH_KEYBOARD_LL` hook | **BLOCKED** |
| **Windows Key** | Suppressed; Start Menu not opened | `NoWinKeys = 1` + WEKF (Enterprise) + `WH_KEYBOARD_LL` hook | **BLOCKED** |
| **Windows + R** | Suppressed; Run prompt not displayed | `NoRun = 1` + WEKF (Enterprise) | **BLOCKED** |
| **Windows + E** | Suppressed; File Explorer not launched | WEKF (Enterprise) + No Explorer running | **BLOCKED** |
| **Windows + D** | Suppressed; Show desktop not available | WEKF (Enterprise) + No desktop | **BLOCKED** |
| **Windows + X** | Suppressed; Quick Link menu not opened | WEKF (Enterprise) | **BLOCKED** |
| **Windows + Tab** | Suppressed; Task View not opened | WEKF (Enterprise) | **BLOCKED** |
| **Ctrl + Shift + Esc** | Suppressed; Task Manager not opened | `DisableTaskMgr = 1` + WEKF (Enterprise) + `WH_KEYBOARD_LL` hook | **BLOCKED** |
| **Ctrl + Alt + Delete** | SAS screen appears (minimized options) | Cannot be intercepted — Windows-controlled. Options minimized via policies. | **RESTRICTED** |

---

## 4. Protected In-App Maintenance Console

- **Access Hotkey**: `Ctrl + Shift + M` (intercepted by low-level keyboard hook).
- **Authentication**: Cryptographic verification against NIST PBKDF2-HMAC-SHA256 hash / Windows DPAPI.
- **Rate-Limiting**: 5 consecutive failed attempts enforce an automated 30-second lockout.
- **Technician Actions**: Real-time workstation diagnostics, network `/health` ping, application restart, controlled exit.
- **Zero Plaintext Secrets**: The maintenance credential is never committed, logged, or exposed in plaintext.

---

## 5. Known Limitations (Explicitly Reported)

| Limitation | Affected Editions | Description |
| :--- | :--- | :--- |
| SAS screen cannot be fully customized | Home, Pro | Some options (Lock, Sign Out) may still appear despite registry policies |
| WEKF unavailable | Home, Pro | Keyboard suppression relies on WH_KEYBOARD_LL hook (user-mode, bypassable) |
| AppLocker audit-only | Pro | Full enforcement requires Enterprise/Education |
| WH_KEYBOARD_LL can be bypassed | All | Another process with a higher-priority hook could intercept first |
| Ctrl+Alt+Delete is Windows-controlled | All | Cannot be intercepted or disabled by any application |
