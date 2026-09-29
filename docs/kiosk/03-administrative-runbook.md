# AxioVital Native Desktop — Administrative Runbook & Operations Guide

> **Architecture: Existing Session Shell Replacement**
> No new user accounts are created. The existing operator session is the protected environment.

## 1. Overview

This runbook defines the operational workflows for hospital system administrators and clinical IT engineers deploying, maintaining, and recovering AxioVital dedicated healthcare workstations.

The architecture maintains two strictly separated security layers:
1. **AxioVital In-App Maintenance Authentication**: Protected credential mechanism for quick biomedical/IT diagnostics, restart, and controlled application exit.
2. **Windows Administrator Authentication**: Operating system recovery and policy control via a separate administrator account.

---

## 2. Deployment Workflows

### 2.1. Prerequisites
- The target workstation has an **existing** designated operator account (standard user, non-admin).
- A **separate** administrator account exists on the machine for recovery.
- AxioVital Native Desktop is built/installed.

### 2.2. Enabling Kiosk Mode via Administrative PowerShell

From an elevated (Run as Administrator) PowerShell prompt:

```powershell
# Enable kiosk mode for the current user (run FROM the operator session, elevated):
Native_Desktop\scripts\kiosk\enable_axiovital_kiosk.ps1

# Or specify a different operator account (run from any admin session):
Native_Desktop\scripts\kiosk\enable_axiovital_kiosk.ps1 -OperatorUser "ClinicOperator"
```

**What this does:**
- Replaces Explorer.exe with AxioVital Supervisor as the shell for the operator.
- Applies per-user lockdown policies (Task Manager, Run, WinKeys, etc.).
- Configures SAS screen restrictions (hides Switch User, Lock, etc.).
- Registers crash recovery watchdog.
- Saves configuration to `C:\ProgramData\AxioVital\Kiosk\kiosk-config.json`.

**What this does NOT do:**
- ❌ Create a new Windows user account
- ❌ Delete or modify any existing user
- ❌ Require user switching

### 2.3. GUI Installation via Setup Wizard
1. Log in to the Windows machine as a member of the local **Administrators** group.
2. Launch `AxioVitalSetup.exe`.
3. On the **Deployment Mode & Destination** screen:
   - Select **Standard Workstation** for developer machines and open clinic desks.
   - Select **Dedicated Healthcare Kiosk Mode** for dedicated exam room or nurse station terminals.
4. Specify the operator account name (existing account) when prompted.
5. Click **Next** and then **Finish**.

### 2.4. Automated Silent Kiosk Deployment (MDM / Intune / SCCM)
```cmd
:: Silent installation with Kiosk mode for existing operator account
AxioVitalSetup.exe --mode kiosk --operator-user ClinicOperator --silent
```

---

## 3. Daily Clinical Operations

### 3.1. Standard Workstation Startup
1. Turn on the workstation.
2. Windows boots and signs into the designated operator account (auto-login or manual).
3. Windows loads the AxioVital Supervisor as the shell (Explorer does NOT start).
4. Supervisor starts the Backend API and launches AxioVital Desktop in fullscreen kiosk mode.
5. AxioVital occupies the entire display in borderless fullscreen presenter mode.
6. Clinical staff sign in using their EHR clinician credentials.
7. The operator cannot minimize, close, or switch away from AxioVital.

---

## 4. Protected In-App Maintenance Console

For quick diagnostic checks, network health testing, or restarting without using a separate admin account:

### Step 1: Open Maintenance Dialog
From within the running AxioVital application, press **`Ctrl + Shift + M`**.

### Step 2: Authenticate
Enter the designated maintenance credential into the secure password prompt.
- **Anti-Tamper Lockout**: 5 consecutive incorrect attempts will trigger a 30-second rate-limit lockout.
- Credential is cryptographically verified against the protected DPAPI / PBKDF2 representation.

### Step 3: Available Actions in Maintenance Console
- **Workstation Diagnostics**: View machine name, OS build, process ID, memory usage, uptime, display resolution.
- **Network Health Check**: Ping the configured backend API `/health` endpoint to verify connectivity and latency.
- **Restart AxioVital**: Gracefully relaunches the desktop application.
- **Exit to Windows**: Controlled exit that unlocks the close protection (Supervisor will restart the desktop).
- **Lock & Return**: Relocks the maintenance console and returns to standard kiosk operation.

---

## 5. Administrative Recovery Procedure (OS-Level)

The separate administrator account is the ultimate recovery mechanism:

### Option 1: Remote Desktop (RDP)
1. Connect to the workstation via Remote Desktop using the admin account.
2. Run `Native_Desktop\scripts\kiosk\disable_axiovital_kiosk.ps1` to restore Explorer shell.

### Option 2: Ctrl+Alt+Delete (if Switch User not hidden)
1. Press **`Ctrl + Alt + Delete`** on the workstation keyboard.
2. Click **Switch user** (if visible).
3. Enter your administrator credentials.
4. Run the disable script.

### Option 3: Safe Mode
1. Boot into Windows Safe Mode (shell overrides are ignored in Safe Mode).
2. Log in as administrator.
3. Run `Native_Desktop\scripts\recovery\recover_windows_shell.ps1` for emergency shell reset.

### Step 3: Perform Maintenance
The administrator logs into a standard Windows desktop with full File Explorer, Task Manager, PowerShell, and administrative rights.

---

## 6. Kiosk Management Operations (Admin CLI)

All administrative actions require elevated privileges:

### 6.1. Verify All Security Controls
```powershell
Native_Desktop\scripts\verification\verify_axiovital_kiosk.ps1
```

### 6.2. Disable Kiosk Mode (Full Rollback to Standard Desktop)
```powershell
Native_Desktop\scripts\kiosk\disable_axiovital_kiosk.ps1
```

The disable operation:
1. Removes WESL Shell Launcher configuration (if present).
2. Removes the `Winlogon\Shell` registry override.
3. Clears restrictive policies under `HKU\<OperatorSID>\Software\Microsoft\Windows\CurrentVersion\Policies`.
4. Removes SAS screen policy restrictions.
5. Disables WEKF Keyboard Filter rules (if configured).
6. Unregisters the auto-restart watchdog.
7. Archives the kiosk config file.
8. Records the `KioskDisabled` event in `kiosk-lifecycle.log`.
9. **Does NOT delete the operator account.** The account is preserved.

### 6.3. Emergency Shell Recovery
```powershell
Native_Desktop\scripts\recovery\recover_windows_shell.ps1
```

---

## 7. Troubleshooting & Recovery

| Symptom | Cause | Resolution |
| :--- | :--- | :--- |
| **AxioVital closes unexpectedly** | Unhandled exception | Supervisor automatically restarts within seconds. Check `C:\ProgramData\AxioVital\Kiosk\logs\kiosk-lifecycle.log`. |
| **Black screen upon kiosk sign-in** | Binary path incorrect or missing | Supervisor enters hold mode, checking for binary every 30s. Sign in as admin via RDP or Safe Mode. Verify exe path. |
| **Task Manager opens on operator account** | Policy hive not loaded during sign-in | Re-run `Native_Desktop\scripts\kiosk\enable_axiovital_kiosk.ps1` to re-apply policies. |
| **Maintenance console locked out** | Excessive invalid attempts | Wait 30 seconds for the rate-limit lockout to expire, then re-enter the correct credential. |
| **Administrator cannot sign in** | Account locked or password expired | Boot into Windows Recovery Mode / Safe Mode or reset password via domain controller. |
| **Cannot find disable script** | Running from operator session (no Explorer) | Use RDP from another machine or boot into Safe Mode to access the script. |
