# AxioVital Native Desktop — Windows Edition Compatibility Matrix

> **Architecture: Existing Session Shell Replacement**
> No new user accounts are created. The existing operator session is configured.

## 1. Feature Support Matrix by Windows Edition

| Feature | Windows 10/11 Enterprise | Windows 10/11 IoT Enterprise | Windows 10/11 Education | Windows 10/11 Pro | Windows 10/11 Home |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Shell Launcher v2 (WESL)** | ✅ Supported | ✅ Supported | ✅ Supported | ⚠️ WMI Unavailable (Fallback to Winlogon Shell) | ⚠️ Winlogon Shell Override Only |
| **Assigned Access (Kiosk)** | ✅ Supported | ✅ Supported | ✅ Supported | ⚠️ Single-App UWP Only | ❌ Unsupported |
| **Keyboard Filter (WEKF)** | ✅ Supported | ✅ Supported | ✅ Supported | ⚠️ Fallback to Low-Level Keyboard Hook | ⚠️ Fallback to Low-Level Keyboard Hook |
| **AppLocker Enforcement** | ✅ Supported | ✅ Supported | ✅ Supported | ⚠️ Audit Only (Fallback to RestrictRun) | ❌ Unsupported |
| **User Policy Lockdown (HKU)**| ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported | ⚠️ Limited |
| **SAS Screen Policies** | ✅ Full Control | ✅ Full Control | ✅ Full Control | ⚠️ Partial (Registry) | ⚠️ Limited |
| **BitLocker Drive Encryption** | ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported | ❌ Unsupported |
| **Windows Defender Antivirus**| ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported |
| **TPM 2.0 & Secure Boot** | ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported | ✅ Supported |

---

## 2. Platform Adaptation & Fallback Strategy

The enable script dynamically detects the running edition and applies the strongest available controls:

### Case A: Windows Enterprise / IoT Enterprise (Tier 1 — Recommended)
- Full Shell Launcher v2 configured via WMI `root\standardcimv2\embedded`.
- Native Keyboard Filtering (WEKF) active at OS kernel level.
- AppLocker policy active (`Set-AppLockerPolicy`).
- User-targeted registry policy restrictions enforced on operator's SID.
- Full SAS screen policy control via Group Policy.
- Controlled auto-restart with zero screen flashing.

### Case B: Windows Pro (Tier 2 — Supported)
- **Shell Mechanism**: User-specific Winlogon Shell override (`HKU\<SID>\Software\Microsoft\Windows NT\CurrentVersion\Winlogon\Shell`).
- **Application Control**: Registry-enforced `RestrictRun = 1` and `Deny_Execute = 1` for removable storage.
- **Keyboard Protection**: In-process Win32 Low-Level Keyboard Hook (`WH_KEYBOARD_LL`) active within `AxioVital.Desktop.exe`.
- **SAS Screen**: Registry policies applied. Some may not take full effect without Group Policy.
- **Auto-Recovery**: Supervisor infinite loop + scheduled task watchdog.

### Case C: Windows Home (Tier 3 — Limited)
- **Shell Mechanism**: Per-user Winlogon Shell override (supported).
- **Policy**: Windows Home has limited policy enforcement via registry. Some restrictions may not apply.
- **Keyboard**: In-process WH_KEYBOARD_LL hook active.
- **SAS Screen**: Limited policy enforcement. Explicitly reported as a limitation.
- **Status**: Functional for testing/development. Not recommended for production healthcare.

---

## 3. Windows Version Requirements

- **Minimum OS Version**: Windows 10 Version 1809 (Build 17763) or higher.
- **Target OS Version**: Windows 11 Enterprise Version 22H2 / 23H2 / 24H2.
- **Architecture**: x64 (AMD64) or ARM64.
- **Runtime Dependencies**: .NET Desktop Runtime 9.0 (included self-contained or machine-installed), Windows App SDK runtime 1.5+.
