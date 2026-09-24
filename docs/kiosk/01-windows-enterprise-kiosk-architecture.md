# AxioVital Native Desktop — Windows Enterprise Healthcare Kiosk Architecture

## 1. Executive Summary

This document defines the production-grade Windows dedicated-device architecture for **AxioVital Native Desktop** operating as an enterprise healthcare workstation (EHR/Clinical Kiosk).

The architecture transforms standard hospital hardware into an immutable, single-purpose medical workstation where non-administrative staff interact exclusively with AxioVital Native Desktop, with OS-level guarantees preventing access to the Windows desktop, system binaries, task management, or arbitrary software.

```
┌────────────────────────────────────────────────────────────────────────┐
│                      HOSPITAL WORKSTATION HARDWARE                     │
│  [TPM 2.0] ──> [UEFI Secure Boot] ──> [Windows Enterprise Kernel]      │
└──────────────────────────────────┬─────────────────────────────────────┘
                                   │
                    ┌──────────────┴──────────────┐
                    ▼                             ▼
       ┌──────────────────────────┐  ┌──────────────────────────┐
       │   Dedicated Kiosk User   │  │   Protected Admin User   │
       │    (AxioVitalKiosk)      │  │     (AxioVitalAdmin)     │
       │  Standard Non-Admin SID  │  │   Full Windows Admin     │
       └────────────┬─────────────┘  └────────────┬─────────────┘
                    │                             │
       ┌────────────▼─────────────┐               │
       │ Native Windows Lockdown  │               │
       │ • Shell Launcher v2      │               │
       │ • AppLocker Allowlisting │               │
       │ • Keyboard Filter        │               │
       │ • GPO / Policy Hive      │               │
       └────────────┬─────────────┘               │
                    │                             │
       ┌────────────▼─────────────┐               │
       │ AxioVital Native Desktop │               │
       │ • Fullscreen Presenter   │               │
       │ • Suppressed Sys Hotkeys │               │
       │ • Auto-Restart on Exit   │               │
       └────────────┬─────────────┘               │
                    │                             │
                    │ TLS 1.3 HTTPS API           │ Full Diagnostics,
                    ▼                             │ Maintenance, &
       ┌──────────────────────────┐               │ Normal Explorer
       │  AxioVital Native API    │               ▼
       │      (AWS Cloud)         │  ┌──────────────────────────┐
       └──────────────────────────┘  │ Windows Desktop Shell    │
                                     └──────────────────────────┘
```

---

## 2. Core Architectural Principles

1. **Kernel & OS-Level Enforcement**: Lockdown is enforced by Windows operating system mechanisms (WESL Shell Launcher, AppLocker, and HKU Registry Policies), not cosmetic client-side hacks (like hiding titlebars or running aggressive process-killing loops).
2. **Account Separation**:
   - `AxioVitalKiosk`: Dedicated local standard account (non-administrative). Restrictions apply **only** to this account's security identifier (SID).
   - `AxioVitalAdmin` / Local Administrators: Retain complete administrative rights, standard Explorer shell, Task Manager, PowerShell, and full recovery tools via the Secure Attention Sequence (`Ctrl+Alt+Delete`).
3. **Immutability & Zero Unauthorized Execution**:
   - Arbitrary binaries from USB drives, downloads, network shares, or user folders are blocked via AppLocker and `Deny_Execute` policies.
   - Core administrative utilities (`cmd.exe`, `powershell.exe`, `taskmgr.exe`, `regedit.exe`, `mmc.exe`) are blocked for the kiosk user.
4. **Resilience & Controlled Auto-Recovery**:
   - If AxioVital exits or crashes, Windows Shell Launcher (`DefaultAction=0`) immediately relaunches the application without flashing the Windows desktop.
   - A background watchdog task acts as a secondary recovery failsafe.
5. **Reversibility**:
   - Every policy modification is backed up to `C:\ProgramData\AxioVital\Kiosk\backup\` prior to enablement.
   - An administrator can execute `AxioVitalKioskManager.ps1 -Disable` at any time to return the workstation to standard operation.

---

## 3. Component Breakdown

### 3.1. Shell Replacement (Shell Launcher v2)
On Windows 10/11 Enterprise and IoT Enterprise, Windows Embedded Shell Launcher (WESL) replaces `explorer.exe` with `AxioVital.Desktop.exe --kiosk` for the `AxioVitalKiosk` SID.
- **Exit Action 0 (Restart Shell)**: Automatically relaunches the executable upon process termination.
- **Fallthrough for Administrators**: Default shell remains `explorer.exe`.

### 3.2. User Policy Hive Lockdown
Applied to `HKU\<KioskUserSID>\Software\Microsoft\Windows\CurrentVersion\Policies`:
- `System\DisableTaskMgr = 1`: Blocks Task Manager invocation.
- `System\DisableLockWorkstation = 0`: **Preserves** the Secure Attention Sequence (`Ctrl+Alt+Delete`), allowing authorized hospital administrators to switch users or lock the workstation.
- `System\DisableChangePassword = 1`: Disallows credential alterations.
- `Explorer\NoRun = 1`: Suppresses `Win+R` Run prompt.
- `Explorer\NoControlPanel = 1`: Disallows access to Windows Settings and classic Control Panel.
- `Explorer\NoWinKeys = 1`: Disables Windows shortcut key triggers.
- `Explorer\NoClose = 1`: Prevents unauthorized OS shutdown from UI menus.
- `Explorer\NoViewContextMenu = 1` & `NoTrayContextMenu = 1`: Suppresses right-click context menus.
- `Explorer\RestrictRun = 1`: Whitelists only approved clinical binaries.

### 3.3. Keyboard Filter (WEKF)
Suppresses hardware key combinations that enable shell escaping:
- `Alt + Tab` (Task Switcher)
- `Win + Key` combinations (`Win+E`, `Win+R`, `Win+I`, `Win+X`)
- `Ctrl + Shift + Esc` (Task Manager shortcut)
- `Alt + F4` (Window close shortcut)

### 3.4. Removable Storage Execution Lockdown
Enforces `Policies\Microsoft\Windows\RemovableStorageDevices\Deny_Execute = 1` for the kiosk account.
- **Preserves Peripherals**: Hardware such as barcode scanners, smart-card readers, and biometric sensors operate normally via USB HID/CCID interfaces.
- **Blocks Malicious Media**: Prevents execution of rogue payloads from flash drives.

---

## 4. Lifecycle Event Audit Logging

All kiosk lifecycle events are recorded in `C:\ProgramData\AxioVital\Kiosk\logs\kiosk-lifecycle.log` with UTC timestamps:
- `KioskEnabled`: Kiosk mode configured and policies enforced.
- `KioskDisabled`: Administrator reversed lockdown policies.
- `AxioVitalStarted`: Process launched in kiosk presenter mode.
- `AxioVitalExited`: Application terminated.
- `AxioVitalRestarted`: Auto-recovery watchdog restored the process.
- `PolicyApplied`: Specific registry or AppLocker policy updated.
- `PolicyRollback`: Reverted to clean configuration snapshot.
- `ConfigurationError`: Failure during provisioning or audit.
- `UnsupportedWindowsFeature`: Feature fallback activated.

*Note: In compliance with HIPAA technical safeguards, audit logs never record passwords, tokens, patient clinical records, or private keys.*
