# AxioVital Native Desktop — Windows Edition Compatibility Matrix

## 1. Feature Support Matrix by Windows Edition

| Feature | Windows 10/11 Enterprise | Windows 10/11 IoT Enterprise | Windows 10/11 Education | Windows 10/11 Pro | Windows 10/11 Home |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Shell Launcher v2 (WESL)** | ✅ Supported | ✅ Supported | ✅ Supported | ⚠️ WMI Unavailable (Fallback to Winlogon Shell) | ❌ Unsupported |
| **Assigned Access (Kiosk)** | ✅ Supported | ✅ Supported | ✅ Supported | ⚠️ Single-App UWP Only | ❌ Unsupported |
| **Keyboard Filter (WEKF)** | ✅ Supported | ✅ Supported | ✅ Supported | ⚠️ Fallback to Low-Level Keyboard Hook | ❌ Unsupported |
| **AppLocker Enforcement** | ✅ Supported | ✅ Supported | ✅ Supported | ⚠️ Audit Only (Fallback to RestrictRun) | ❌ Unsupported |
| **User Policy Lockdown (HKU)**| ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported | ⚠️ Limited |
| **BitLocker Drive Encryption** | ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported | ❌ Unsupported |
| **Windows Defender Antivirus**| ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported |
| **TPM 2.0 & Secure Boot** | ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported |

---

## 2. Platform Adaptation & Fallback Strategy

To guarantee that hospital IT can deploy on diverse fleets without risking system corruption, `AxioVitalKioskManager.ps1` dynamically detects the running edition and applies the strongest available controls:

### Case A: Windows Enterprise / IoT Enterprise (Tier 1 — Recommended)
- Full Shell Launcher v2 configured via WMI `root\standardcimv2\embedded`.
- Native Keyboard Filtering (WEKF) active.
- AppLocker policy active (`Set-AppLockerPolicy`).
- User-targeted Group Policy restrictions enforced on `AxioVital-Operator` SID.
- Controlled auto-restart with zero screen flashing.

### Case B: Windows Pro (Tier 2 — Supported)
- **Shell Mechanism**: User-specific Winlogon Shell override (`HKU\<SID>\Software\Microsoft\Windows NT\CurrentVersion\Winlogon\Shell = "AxioVital.Desktop.exe --kiosk"`).
- **Application Control**: Registry-enforced `RestrictRun = 1` and `Deny_Execute = 1` for removable storage.
- **Keyboard Protection**: In-process Win32 Low-Level Keyboard Hook (`WH_KEYBOARD_LL`) active within `AxioVital.Desktop.exe`.
- **Auto-Recovery**: Scheduled task watchdog running in session context.

### Case C: Windows Home (Tier 3 — Unsupported for Production Healthcare)
- **Policy**: Windows Home does not support local security policies, group policy hives, or domain management.
- **Status**: The installer and manager script explicitly block kiosk activation on Windows Home and log `UnsupportedWindowsFeature`. Development mode remains functional for local testing.

---

## 3. Windows Version Requirements

- **Minimum OS Version**: Windows 10 Version 1809 (Build 17763) or higher.
- **Target OS Version**: Windows 11 Enterprise Version 22H2 / 23H2 / 24H2.
- **Architecture**: x64 (AMD64) or ARM64.
- **Runtime Dependencies**: .NET Desktop Runtime 9.0 (included self-contained or machine-installed), Windows App SDK runtime 1.5+.
