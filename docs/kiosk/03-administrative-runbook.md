# AxioVital Native Desktop — Administrative Runbook & Operations Guide

## 1. Overview

This runbook defines the operational workflows for hospital system administrators and clinical IT engineers deploying, maintaining, and recovering AxioVital dedicated healthcare workstations.

The architecture maintains two strictly separated security layers:
1. **AxioVital In-App Maintenance Authentication**: Protected credential mechanism for quick biomedical/IT diagnostics, restart, and controlled application exit.
2. **Windows Administrator Authentication**: Operating system recovery and policy control via Secure Attention Sequence (`Ctrl+Alt+Delete`).

---

## 2. Deployment Workflows

### 2.1. GUI Installation via Setup Wizard
1. Log in to the Windows machine as a member of the local **Administrators** group.
2. Launch `AxioVitalSetup.exe`.
3. On the **Deployment Mode & Destination** screen:
   - Select **Standard Workstation** for developer machines and open clinic desks.
   - Select **Dedicated Healthcare Kiosk Mode** for dedicated exam room or nurse station terminals.
4. Click **Next** to proceed with installation and automatic policy configuration for `AxioVital-Operator`.
5. Click **Finish**.

### 2.2. Automated Silent Kiosk Deployment (MDM / Intune / SCCM)
To deploy silently across hospital fleets:

```cmd
:: Machine-wide silent installation with Kiosk mode enabled for AxioVital-Operator
AxioVitalSetup.exe --mode kiosk --kiosk-user AxioVital-Operator --silent
```

### 2.3. Enabling Kiosk Mode via Administrative PowerShell
If AxioVital Native Desktop is already installed on the machine:

```powershell
# Open PowerShell as Administrator
cd "C:\Program Files\AxioVital\AxioVital.Desktop\scripts\kiosk"

# Enable Kiosk mode (creates AxioVital-Operator user and enforces policies)
.\AxioVitalKioskManager.ps1 -Action Enable -KioskUser "AxioVital-Operator" -ExePath "C:\Program Files\AxioVital\AxioVital.Desktop\AxioVital.Desktop.exe"
```

---

## 3. Daily Clinical Operations

### 3.1. Standard Workstation Startup
1. Turn on the workstation.
2. Windows boots and signs into `AxioVital-Operator` automatically (if AutoLogon configured) or by selecting the operator account.
3. Windows bypasses the desktop and immediately launches `AxioVital.Desktop.exe --kiosk` as the shell.
4. AxioVital occupies the entire display in borderless fullscreen presenter mode.
5. Clinical staff sign in using their EHR clinician credentials.
6. The operator cannot minimize, close, or switch away from AxioVital.

---

## 4. Protected In-App Maintenance Console

For quick diagnostic checks, network health testing, or restarting without switching Windows accounts:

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
- **Exit to Windows**: Controlled exit that unlocks the close protection and permits exiting to the operating system.
- **Lock & Return**: Relocks the maintenance console and returns to standard kiosk operation.

---

## 5. Administrative Recovery Procedure (OS-Level)

The Windows administrator account remains the ultimate recovery mechanism:

### Step 1: Trigger Secure Attention Sequence (SAS)
Press **`Ctrl + Alt + Delete`** on the workstation keyboard.
- The Windows Security Screen appears.

### Step 2: Switch to Administrator Account
1. Click **Switch user** (or **Sign out**).
2. Enter your authorized administrator credentials (e.g., `.\AxioVital-Admin`).
3. Press **Enter**.

### Step 3: Perform Maintenance
The administrator logs into a standard Windows desktop with full File Explorer, Task Manager, PowerShell, and administrative rights.

---

## 6. Kiosk Management Operations (Admin CLI)

All administrative actions require elevated privileges:

### 6.1. Audit & Show Kiosk Status
```powershell
.\AxioVitalKioskManager.ps1 -Action Status
```

### 6.2. Validate All 25 Security Controls
```powershell
.\AxioVitalKioskManager.ps1 -Action Validate -KioskUser "AxioVital-Operator"
```

### 6.3. Repair Corrupted or Tampered Kiosk Configuration
```powershell
.\AxioVitalKioskManager.ps1 -Action Repair -KioskUser "AxioVital-Operator"
```

### 6.4. Disable Kiosk Mode (Full Rollback to Standard Desktop)
```powershell
.\AxioVitalKioskManager.ps1 -Action Disable -KioskUser "AxioVital-Operator"
```

The disable operation:
1. Removes WESL Shell Launcher configuration.
2. Removes the `Winlogon\Shell` registry override.
3. Clears restrictive policies under `HKU\<OperatorSID>\Software\Microsoft\Windows\CurrentVersion\Policies`.
4. Unregisters the auto-restart watchdog.
5. Records the `KioskDisabled` event in `kiosk-lifecycle.log`.

---

## 7. Troubleshooting & Recovery

| Symptom | Cause | Resolution |
| :--- | :--- | :--- |
| **AxioVital closes unexpectedly** | Unhandled exception | Shell Launcher / Watchdog automatically restarts the process within 30 seconds. Check `C:\ProgramData\AxioVital\Kiosk\logs\kiosk-lifecycle.log`. |
| **Black screen upon kiosk sign-in** | Binary path incorrect or missing | Sign in as Administrator via `Ctrl+Alt+Del`. Run `.\AxioVitalKioskManager.ps1 -Action Status` to verify executable path. |
| **Task Manager opens on operator account** | Policy hive unloaded during sign-in | Run `.\AxioVitalKioskManager.ps1 -Action Repair` to re-apply the policy. |
| **Maintenance console locked out** | Excessive invalid attempts | Wait 30 seconds for the rate-limit lockout to expire, then re-enter the correct credential. |
| **Administrator cannot sign in** | Account locked or password expired | Boot into Windows Recovery Mode / Safe Mode or reset password via domain controller. |
