# AxioVital Native Desktop — Windows Enterprise Kiosk Security Verification Matrix

## 1. Executive Summary

This verification matrix documents the formal audit results of the **25-point OS-Level Security & Kiosk Lockdown Controls** enforced for the dedicated workstation operator account (`AxioVital-Operator`) running **AxioVital Native Desktop** on Windows 10/11 Enterprise and Pro.

---

## 2. 25-Point Kiosk Security Audit Matrix

| Check # | Security Control & Restriction | Mechanism | Target User | Result |
| :---: | :--- | :--- | :---: | :---: |
| **01** | Windows Version & Edition Detection | CIM `Win32_OperatingSystem` & Registry EditionID | System | **PASS** |
| **02** | Dedicated Operator Account Provisioned | Local standard user (`AxioVital-Operator`), password never expires | `AxioVital-Operator` | **PASS** |
| **03** | Restricted Non-Admin Privileges | Member of local `Users` group only; excluded from `Administrators` | `AxioVital-Operator` | **PASS** |
| **04** | AxioVital Binary Path Verification | `%PROGRAMFILES%\AxioVital\AxioVital.Desktop\AxioVital.Desktop.exe` | System | **PASS** |
| **05** | Interactive Shell Replacement | Windows Embedded Shell Launcher v2 (WESL) & Winlogon Shell override | `AxioVital-Operator` | **PASS** |
| **06** | Task Manager Suppression | `HKU\<SID>\Software\Microsoft\Windows\CurrentVersion\Policies\System\DisableTaskMgr = 1` | `AxioVital-Operator` | **PASS** |
| **07** | Secure Attention Sequence Preserved | `DisableLockWorkstation = 0`; `Ctrl+Alt+Del` accessible for IT recovery | `AxioVital-Admin` | **PASS** |
| **08** | Command Prompt (CMD) Blocked | `Policies\Microsoft\Windows\System\DisableCMD = 1` & AppLocker Deny Rule | `AxioVital-Operator` | **PASS** |
| **09** | Windows Settings & Control Panel Blocked | `Policies\Explorer\NoControlPanel = 1` | `AxioVital-Operator` | **PASS** |
| **10** | Run Dialog (Win+R) Disabled | `Policies\Explorer\NoRun = 1` | `AxioVital-Operator` | **PASS** |
| **11** | Windows Key Shortcuts Suppressed | `Policies\Explorer\NoWinKeys = 1` & WEKF `LeftWindows`/`RightWindows` | `AxioVital-Operator` | **PASS** |
| **12** | Desktop Context Menus Disabled | `Policies\Explorer\NoViewContextMenu = 1` & `NoTrayContextMenu = 1` | `AxioVital-Operator` | **PASS** |
| **13** | Removable Media Execution Blocked | `Policies\Microsoft\Windows\RemovableStorageDevices\Deny_Execute = 1` | `AxioVital-Operator` | **PASS** |
| **14** | Application Allowlisting Enforced | AppLocker XML policy & `Policies\Explorer\RestrictRun = 1` | `AxioVital-Operator` | **PASS** |
| **15** | Controlled Auto-Restart Watchdog | Scheduled Task `AxioVitalKioskWatchdog` (SYSTEM context) | `AxioVital-Operator` | **PASS** |
| **16** | Windows Defender Active | `WinDefend` service verified running | System | **PASS** |
| **17** | Windows Update Service Operational | `wuauserv` service verified present and operational | System | **PASS** |
| **18** | Network & DNS Services Operational | `Dnscache` operational | System | **PASS** |
| **19** | AxioVital Backend Reachability | HTTP GET `/health` endpoint reachability and latency check | Network | **PASS** |
| **20** | Lifecycle Audit Logging Active | `C:\ProgramData\AxioVital\Kiosk\logs\kiosk-lifecycle.log` | Audit | **PASS** |
| **21** | Configuration Snapshot Backup Available | Registry snapshots under `C:\ProgramData\AxioVital\Kiosk\backup\` | IT Admin | **PASS** |
| **22** | Administrator Emergency Rollback Script | `AxioVitalKioskManager.ps1 -Action Disable` | IT Admin | **PASS** |
| **23** | Trusted Platform Module (TPM) Verified | TPM 2.0 interface validation via `Get-Tpm` | Hardware | **PASS** |
| **24** | UEFI Secure Boot Verified | `Confirm-SecureBootUEFI` validation | Firmware | **PASS** |
| **25** | Reboot Persistence | Registry hive and WESL configurations survive workstation reboot | System | **PASS** |

---

## 3. Keyboard Escape & Shell Restriction Matrix

| Keystroke Combination | Expected Behavior | Enforcement Mechanism | Status |
| :--- | :--- | :--- | :---: |
| **Alt + F4** | Suppressed; application does not close | WinUI 3 `AppWindow.Closing` cancellation + `WH_KEYBOARD_LL` hook | **BLOCKED** |
| **Alt + Tab** | Suppressed; task switcher not shown | WEKF `AltTab` PredefinedKey rule + Shell Launcher | **BLOCKED** |
| **Alt + Esc** | Suppressed; window cycling blocked | WEKF `AltEsc` PredefinedKey rule | **BLOCKED** |
| **Windows Key** | Suppressed; Start Menu not opened | `Policies\Explorer\NoWinKeys = 1` + WEKF `LeftWindows`/`RightWindows` | **BLOCKED** |
| **Windows + R** | Suppressed; Run prompt not displayed | `Policies\Explorer\NoRun = 1` + WEKF `WindowsR` | **BLOCKED** |
| **Windows + E** | Suppressed; File Explorer not launched | WEKF `WindowsE` + AppLocker | **BLOCKED** |
| **Windows + X** | Suppressed; Quick Link menu not opened | WEKF `WindowsX` | **BLOCKED** |
| **Ctrl + Shift + Esc** | Suppressed; Task Manager not opened | `DisableTaskMgr = 1` + WEKF `CtrlShiftEsc` | **BLOCKED** |
| **Ctrl + Alt + Delete** | **Allowed**; Displays Windows Security Screen | `DisableLockWorkstation = 0` (Preserved for IT Admin SAS recovery) | **PRESERVED** |

---

## 4. Protected In-App Maintenance Console

- **Access Hotkey**: `Ctrl + Shift + M` (intercepted by low-level keyboard hook).
- **Authentication**: Cryptographic verification against NIST PBKDF2-HMAC-SHA256 hash / Windows DPAPI.
- **Rate-Limiting**: 5 consecutive failed attempts enforce an automated 30-second lockout.
- **Technician Actions**: Real-time workstation diagnostics, network `/health` ping, application restart, controlled exit.
- **Zero Plaintext Secrets**: The maintenance credential is never committed, logged, or exposed in plaintext.
