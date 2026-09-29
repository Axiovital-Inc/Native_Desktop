# AxioVital Native Desktop — Windows Enterprise Healthcare Kiosk Architecture

> **Architecture: Existing Session Shell Replacement**
> This document was updated to reflect the corrected architecture. AxioVital does NOT create
> a separate Windows user account. The existing designated operator session becomes the
> protected environment by replacing Explorer.exe with the AxioVital Supervisor as the shell.

## 1. Executive Summary

This document defines the production-grade Windows dedicated-device architecture for **AxioVital Native Desktop** operating as an enterprise healthcare workstation (EHR/Clinical Kiosk).

The architecture transforms the **existing designated operator session** into an immutable, single-purpose medical workstation where non-administrative clinical staff interact exclusively with AxioVital Native Desktop, with OS-level guarantees preventing access to the Windows desktop, system binaries, task management, or arbitrary software.

**No new Windows user accounts are created.** The existing operator session IS the protected environment.

```
┌────────────────────────────────────────────────────────────────────────┐
│                      HOSPITAL WORKSTATION HARDWARE                     │
│  [TPM 2.0] ──> [UEFI Secure Boot] ──> [Windows Enterprise Kernel]      │
└──────────────────────────────────┬─────────────────────────────────────┘
                                   │
                    ┌──────────────┴──────────────┐
                    ▼                             ▼
       ┌──────────────────────────┐  ┌──────────────────────────┐
       │ Existing Operator User   │  │   Protected Admin User   │
       │ (Designated Operator)    │  │   (Separate Admin Acct)  │
       │ Standard Non-Admin SID   │  │   Full Windows Admin     │
       └────────────┬─────────────┘  └────────────┬─────────────┘
                    │                             │
       ┌────────────▼─────────────┐               │
       │ Native Windows Lockdown  │               │
       │ • Shell Launcher v2      │               │
       │ • AppLocker Allowlisting │               │
       │ • Keyboard Filter (WEKF) │               │
       │ • GPO / Policy Hive      │               │
       └────────────┬─────────────┘               │
                    │                             │
       ┌────────────▼─────────────┐               │
       │ AxioVital Native Desktop │               │
       │ • Fullscreen Presenter   │               │
       │ • Suppressed Sys Hotkeys │               │
       │ • Auto-Restart on Exit   │               │
       │ • Protected Maint. Mode  │               │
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

1. **Kernel & OS-Level Enforcement**: Lockdown is enforced by Windows operating system mechanisms (WESL Shell Launcher, AppLocker, WEKF, and HKU Registry Policies), not cosmetic client-side hacks.
2. **Existing Session Architecture**:
   - The designated operator account is an **existing** Windows user. AxioVital does NOT create new user accounts.
   - Restrictions apply to the operator's own security identifier (SID) via per-user Winlogon Shell override or WESL Shell Launcher.
   - A separate administrator account retains complete administrative rights, standard Explorer shell, Task Manager, PowerShell, and full recovery tools.
3. **Immutability & Zero Unauthorized Execution**:
   - Arbitrary binaries from USB drives, downloads, network shares, or user folders are blocked via AppLocker and `Deny_Execute` policies.
   - Core administrative utilities (`cmd.exe`, `powershell.exe`, `taskmgr.exe`, `regedit.exe`, `mmc.exe`, `wt.exe`) are blocked for the operator user.
4. **Resilience & Controlled Auto-Recovery**:
   - The AxioVital Supervisor acts as the shell process. If AxioVital Desktop exits or crashes, the Supervisor immediately relaunches it.
   - The Supervisor itself never exits voluntarily — it IS the shell.
   - A background watchdog task acts as a secondary recovery failsafe.
5. **Protected Maintenance Mode**:
   - Hidden technician interface triggered via `Ctrl+Shift+M`.
   - Authenticated against a Windows-protected representation (DPAPI / NIST PBKDF2-HMAC-SHA256).
   - Rate-limited against brute force attempts with automatic lockout.
   - Allows controlled restart, diagnostic reporting, and authorized technician session exit.
6. **Reversibility & Safe IT Management**:
   - Every policy modification is backed up to `C:\ProgramData\AxioVital\Kiosk\backup\` prior to enablement.
   - An administrator can execute `scripts/kiosk/disable_axiovital_kiosk.ps1` at any time to return the workstation to standard desktop operation.
   - The operator account is NEVER deleted — only its shell and policies are restored.

---

## 3. Component Breakdown

### 3.1. Shell Replacement (Tiered)

**Tier 1 — WESL Shell Launcher v2 (Enterprise/IoT/Education)**:
On supported editions, Windows Embedded Shell Launcher (WESL) replaces `explorer.exe` with the AxioVital Supervisor for the operator's SID.
- **Exit Action 1 (Restart Shell)**: Automatically relaunches the supervisor upon process termination.
- **Fallthrough for Administrators**: Default shell remains `explorer.exe`.

**Tier 2 — Per-User Winlogon Shell Override (All Editions)**:
On Home/Pro, `HKCU\Software\Microsoft\Windows NT\CurrentVersion\Winlogon\Shell` is set to the AxioVital Supervisor.
- Explorer never starts for the operator session.
- The Supervisor starts Backend + Desktop and supervises the process lifecycle.

### 3.2. User Policy Hive Lockdown
Applied to the operator's registry hive (`HKU\<OperatorSID>\Software\Microsoft\Windows\CurrentVersion\Policies`):
- `System\DisableTaskMgr = 1`: Blocks Task Manager invocation.
- `System\DisableLockWorkstation = 1`: Removes Lock option from SAS screen.
- `System\DisableChangePassword = 1`: Disallows credential alterations.
- `Explorer\NoRun = 1`: Suppresses `Win+R` Run prompt.
- `Explorer\NoControlPanel = 1`: Disallows access to Windows Settings and classic Control Panel.
- `Explorer\NoWinKeys = 1`: Disables Windows shortcut key triggers.
- `Explorer\NoClose = 1`: Prevents unauthorized sign-out from UI menus.
- `Explorer\NoViewContextMenu = 1` & `NoTrayContextMenu = 1`: Suppresses right-click context menus.
- `Explorer\RestrictRun = 1`: Whitelists only approved clinical binaries.

### 3.3. SAS Screen Policy Restrictions
- `HKLM\...\Policies\System\HideFastUserSwitching = 1`: Removes "Switch User" from SAS screen and login screen.
- Task Manager, Lock, Change Password, and Sign Out are removed from the SAS screen for the operator via per-user policies.

**Limitation:** On Windows Home/Pro, some SAS screen policies may not be fully enforced. This is a Windows edition limitation and is explicitly reported, not silently ignored.

### 3.4. Keyboard Filter (WEKF)
On Enterprise/IoT, suppresses hardware key combinations at the OS kernel level:
- `Alt + Tab` (Task Switcher)
- `Alt + Esc` (Application Switcher)
- `Win + Key` combinations (`Win+E`, `Win+R`, `Win+I`, `Win+X`, `Win+D`, `Win+Tab`)
- `Ctrl + Shift + Esc` (Task Manager shortcut)
- `Alt + F4` (Window close shortcut)

On other editions, an in-process Win32 Low-Level Keyboard Hook (`WH_KEYBOARD_LL`) provides equivalent suppression.

### 3.5. Removable Storage Execution Lockdown
Enforces `Policies\Microsoft\Windows\RemovableStorageDevices\Deny_Execute = 1` for the operator account.
- **Preserves Peripherals**: Hardware such as barcode scanners, smart-card readers, and biometric sensors operate normally via USB HID/CCID interfaces.
- **Blocks Malicious Media**: Prevents execution of rogue payloads from flash drives.

---

## 4. Boot & Lifecycle Flow

```
                      POWER ON
                         │
                         ▼
                    Windows Boot
                         │
                         ▼
           Windows Security Initialization
                         │
                         ▼
           Existing Operator Account Login
              (Auto-login or manual)
                         │
                         ▼
        Shell = AxioVital Supervisor (NOT Explorer)
                         │
                         ▼
         Supervisor starts Backend + Desktop
                         │
                         ▼
            FULLSCREEN / IMMUTABLE KIOSK
          (No Explorer Shell, No Desktop)
```

---

## 5. Lifecycle Event Audit Logging

All kiosk lifecycle events are recorded in `C:\ProgramData\AxioVital\Kiosk\logs\kiosk-lifecycle.log` with UTC timestamps:
- `KioskEnabled`: Kiosk mode configured and policies enforced.
- `KioskDisabled`: Administrator reversed lockdown policies.
- `AxioVitalStarted`: Process launched in kiosk presenter mode.
- `AxioVitalExited`: Application terminated.
- `AxioVitalRestarted`: Supervisor relaunched the process after exit/crash.
- `AbnormalTermination`: Desktop exited with non-zero exit code.
- `CrashThrottle`: Rapid crash frequency detected, throttling restart.
- `PolicyApplied`: Specific registry or policy updated.
- `ConfigurationError`: Failure during provisioning or audit.
- `UnsupportedWindowsFeature`: Feature fallback activated.
- `SupervisorStarted`: Supervisor process initialized as shell.

*Note: In compliance with HIPAA technical safeguards, audit logs never record passwords, tokens, patient clinical records, or private keys.*
