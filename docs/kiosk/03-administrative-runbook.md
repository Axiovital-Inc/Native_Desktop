# AxioVital Native Desktop — Administrative Runbook & Operations Guide

## 1. Overview

This runbook defines the operational workflows for hospital system administrators and clinical IT engineers deploying, maintaining, and recovering AxioVital dedicated healthcare workstations.

---

## 2. Deployment Workflows

### 2.1. GUI Installation via Setup Wizard
1. Log in to the Windows machine as a member of the local **Administrators** group.
2. Launch `AxioVital-Setup.exe`.
3. On the **Deployment Mode & Destination** screen:
   - Select **Standard Workstation** for developer machines and open clinic desks.
   - Select **Dedicated Healthcare Kiosk Mode** for dedicated exam room or nurse station terminals.
4. Click **Next** to proceed with installation and automatic policy configuration.
5. Click **Finish**.

### 2.2. Automated Silent Kiosk Deployment (MDM / Intune / SCCM)
To deploy silently across hospital fleets:

```cmd
:: Machine-wide silent installation with Kiosk mode enabled
AxioVital-Setup.exe --mode kiosk --silent
```

### 2.3. Enabling Kiosk Mode via Administrative PowerShell
If AxioVital Native Desktop is already installed on the machine:

```powershell
# Open PowerShell as Administrator
cd "C:\Program Files\AxioVital\AxioVital.Desktop\scripts\kiosk"

# Enable Kiosk mode (creates AxioVitalKiosk user and enforces policies)
.\AxioVitalKioskManager.ps1 -Action Enable -KioskUser "AxioVitalKiosk" -ExePath "C:\Program Files\AxioVital\AxioVital.Desktop\AxioVital.Desktop.exe"
```

---

## 3. Daily Clinical Operations

### 3.1. Standard Workstation Startup
1. Turn on the workstation.
2. If AutoLogon is enabled, the workstation signs into `AxioVitalKiosk` automatically.
3. Windows bypasses the desktop and immediately launches `AxioVital.Desktop.exe --kiosk`.
4. AxioVital occupies the entire display in borderless fullscreen presenter mode.
5. Clinical staff sign in using their EHR clinician credentials.

---

## 4. Maintenance & Administrative Escape Procedure

Clinical users cannot exit the application or access Windows. When IT maintenance is required:

### Step 1: Trigger Secure Attention Sequence (SAS)
Press **`Ctrl + Alt + Delete`** on the workstation keyboard.
- The Windows Security Screen appears.

### Step 2: Switch to Administrator Account
1. Click **Switch user** (or **Sign out**).
2. Enter your authorized administrator credentials (e.g., `.\AxioVitalAdmin`).
3. Press **Enter**.

### Step 3: Perform Maintenance
The administrator logs into a standard Windows desktop with full File Explorer, Task Manager, PowerShell, and administrative rights.

---

## 5. Emergency Rollback / Disabling Kiosk Mode

If maintenance requires restoring standard desktop behavior for the kiosk user:

```powershell
# Open PowerShell as Administrator
cd "C:\Program Files\AxioVital\AxioVital.Desktop\scripts\kiosk"

# Revert all kiosk restrictions and restore default shell
.\AxioVitalKioskManager.ps1 -Action Disable -KioskUser "AxioVitalKiosk"
```

The script:
1. Removes WESL Shell Launcher configuration.
2. Removes the `Winlogon\Shell` registry override.
3. Clears restrictive policies under `HKU\<KioskSID>\Software\Microsoft\Windows\CurrentVersion\Policies`.
4. Unregisters the auto-restart watchdog.
5. Records the `KioskDisabled` event in `kiosk-lifecycle.log`.

---

## 6. Verification & Diagnostic Health Checks

To audit workstation security compliance and verify all 25 controls:

```powershell
# Run the 25-point automated verification suite
.\Test-AxioVitalKiosk.ps1 -KioskUser "AxioVitalKiosk" -BackendApiUrl "http://localhost:5001"
```

To view a concise system status summary:

```powershell
.\AxioVitalKioskManager.ps1 -Action Status
```

---

## 7. Troubleshooting & Recovery

| Symptom | Cause | Resolution |
| :--- | :--- | :--- |
| **AxioVital closes unexpectedly** | Unhandled exception | Shell Launcher / Watchdog will automatically restart the process within 30 seconds. Check `C:\ProgramData\AxioVital\Kiosk\logs\kiosk-lifecycle.log` and `logs\axiovital-desktop-.log`. |
| **Black screen upon kiosk sign-in** | Binary path incorrect or missing | Sign in as Administrator via `Ctrl+Alt+Del`. Run `.\AxioVitalKioskManager.ps1 -Action Status` to verify executable path. |
| **Task Manager opens on kiosk account** | Policy hive unloaded during sign-in | Run `.\AxioVitalKioskManager.ps1 -Action Enable` to re-apply the policy. |
| **Administrator cannot sign in** | Account locked or password expired | Boot into Windows Recovery Mode / Safe Mode or reset password via domain controller. |
