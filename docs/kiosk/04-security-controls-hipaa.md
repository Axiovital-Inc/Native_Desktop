# AxioVital Native Desktop — HIPAA & Enterprise Security Controls Mapping

## 1. Compliance Mapping Table

| HIPAA Security Rule Standard | Regulatory Citation | AxioVital Enterprise Kiosk Implementation |
| :--- | :--- | :--- |
| **Workstation Use** | 45 CFR § 164.310(b) | • Dedicated single-app shell prevents arbitrary application usage.<br>• OS lockdown restricts unauthorized software execution.<br>• Screen lock timeouts enforced via local security policy. |
| **Workstation Security** | 45 CFR § 164.310(c) | • Borderless fullscreen presenter prevents accidental desktop exposure.<br>• Alt+Tab and taskbar hiding prevent background window viewing.<br>• Secure Attention Sequence required for privilege escalation. |
| **Device & Media Controls** | 45 CFR § 164.310(d)(1) | • `Deny_Execute` policy enforced on removable media/USB storage.<br>• AppLocker restricts execution strictly to `%PROGRAMFILES%\AxioVital\*`.<br>• Clinical peripherals (scanners, smartcards) allowed via USB HID. |
| **Unique User Identification** | 45 CFR § 164.312(a)(2)(i) | • `AxioVital-Operator` acts as workstation shell only; EHR clinical users must authenticate via individual JWT/MFA credentials within AxioVital. |
| **Emergency Access Procedure** | 45 CFR § 164.312(a)(2)(ii) | • Standardized SAS (`Ctrl+Alt+Del`) escape workflow allows authorized hospital IT to access administrative recovery account (`AxioVital-Admin`). |
| **Automatic Logoff** | 45 CFR § 164.312(a)(2)(iii) | • Inactivity timer terminates user clinical session and returns to the EHR login view.<br>• Screensaver/lock screen engaged after inactivity threshold. |
| **Audit Controls** | 45 CFR § 164.312(b) | • Comprehensive lifecycle logging in `kiosk-lifecycle.log`.<br>• Windows Event Viewer tracks Logon/Logoff events (Event IDs 4624/4634).<br>• Zero sensitive data (passwords, tokens, PHI) in system logs. |
| **Transmission Security** | 45 CFR § 164.312(e)(1) | • All communications with AxioVital Native Backend require TLS 1.2/1.3.<br>• Direct database access is strictly prohibited; all requests route via REST API.<br>• Sensitive configuration values encrypted or sourced via environment variables. |

---

## 2. Threat Model & Countermeasures

| Threat Vector | Potential Impact | Countermeasure |
| :--- | :--- | :--- |
| **USB Rubber Ducky / BadUSB** | Keystroke injection to launch `cmd.exe` or `powershell.exe` | • `DisableCMD = 1` blocks command prompt.<br>• AppLocker denies execution of `cmd.exe` and `powershell.exe` for standard operator account.<br>• `NoRun = 1` disables Win+R. |
| **USB Flash Drive Malicious Payload** | Execution of malware from removable drive | • `RemovableStorageDevices\Deny_Execute = 1` prevents running any binary from external storage.<br>• AppLocker allows only files in `%PROGRAMFILES%\AxioVital\*` and `%WINDIR%\*`. |
| **Task Manager Hijacking** | Killing clinical app or launching processes via "Run new task" | • `DisableTaskMgr = 1` disables Task Manager.<br>• `Ctrl+Shift+Esc` hotkey suppressed by WEKF and in-app hook. |
| **Escape via Browser Links** | Clicking help links to open full web browser | • No default browser registered for the `AxioVital-Operator` user.<br>• RestrictRun and AppLocker prevent unauthorized browser launching (Chrome, Edge, Firefox blocked). |
| **Credential Dumping from Disk** | Extraction of credentials from desktop binary | • Zero database credentials stored in desktop client.<br>• All authentication handled via backend API tokens.<br>• In-app maintenance password protected via DPAPI / NIST PBKDF2-HMAC-SHA256 with rate limiting; plaintext is NEVER stored in files, code, or logs. |
