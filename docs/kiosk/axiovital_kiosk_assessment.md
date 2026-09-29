 # AxioVital Kiosk Assessment

## Architecture: Existing Session Shell Replacement

### Design Summary

AxioVital Native Protected Environment transforms the **existing** designated
Windows operator session into a locked-down healthcare kiosk environment.

**It does NOT create a separate Windows user account.**

The operator's session becomes the AxioVital environment:

```
Windows Boot
     ↓
Auto-login to existing operator account
     ↓
Winlogon loads AxioVital Supervisor (NOT Explorer.exe)
     ↓
Supervisor starts Backend + Desktop
     ↓
AxioVital Desktop = fullscreen borderless kiosk
     ↓
No Taskbar, No Start Menu, No Explorer Desktop
```

### Tiered Shell Replacement

| Tier | Mechanism | Availability | Robustness |
|------|-----------|-------------|------------|
| 1 | WESL Shell Launcher v2 | Enterprise/IoT/Education | Highest — Microsoft-certified kiosk mechanism |
| 2 | Per-User Winlogon Shell Override | All editions (Home/Pro/Enterprise) | High — standard NT shell replacement |
| 3 | Machine-Wide Winlogon Shell Override | All editions (fallback) | Medium — affects all users |

### Tiered Keyboard Restriction

| Tier | Mechanism | Availability | Robustness |
|------|-----------|-------------|------------|
| 1 | WEKF Keyboard Filter | Enterprise/IoT/Education | Highest — OS kernel-level |
| 2 | WH_KEYBOARD_LL Hook (in-process) | All editions | High — user-mode hook, can be bypassed by other hooks |
| 3 | Registry Policy (NoWinKeys) | All editions | Medium — Explorer policy, depends on Explorer running |

### Ctrl+Alt+Delete (Secure Attention Sequence)

**Cannot be intercepted by any application.** This is by Windows design.

We apply policies to minimize the SAS screen's usefulness as an escape path:

| SAS Option | Policy Applied | Effect |
|-----------|---------------|--------|
| Task Manager | DisableTaskMgr (user hive) | Removed from SAS screen for operator |
| Switch User | HideFastUserSwitching (machine) | Hidden from SAS and login screen |
| Lock | DisableLockWorkstation (user hive) | Removed from SAS screen for operator |
| Sign Out | NoClose (user hive) | Removed from Explorer/SAS for operator |
| Change Password | DisableChangePassword (user hive) | Removed from SAS screen for operator |

**Windows Edition Limitation:** On Home/Pro, some of these policies may not be fully enforced.
On Enterprise/Education/IoT, Group Policy provides stronger SAS screen control.

This limitation is **explicitly reported**, not silently ignored.

### Administrator Recovery Path

The operator cannot escape AxioVital. An authorized administrator can:

1. **Remote Desktop (RDP):** Log in with the admin account remotely
2. **Ctrl+Alt+Delete → Switch User (if not hidden):** Log into admin account
3. **Safe Mode:** Boot into Safe Mode where shell overrides are ignored
4. **Run `scripts/kiosk/disable_axiovital_kiosk.ps1`:** Restores Explorer and removes all policies
5. **Run `scripts/recovery/recover_windows_shell.ps1`:** Emergency machine-wide shell reset

The administrator account is **never** locked down.

### Security Assessment

| Threat | Mitigation | Residual Risk |
|--------|-----------|--------------|
| Alt+Tab to other windows | WH_KEYBOARD_LL hook + WEKF (Enterprise) | Low (no other windows without Explorer) |
| Windows key shortcuts | NoWinKeys policy + hook suppression | Low |
| Ctrl+Alt+Delete escape | SAS policy restrictions | Medium (depends on Windows edition) |
| Task Manager | DisableTaskMgr policy | Low |
| CMD/PowerShell access | DisableCMD + RestrictRun allowlist | Low |
| USB bootable/executable | Deny_Execute policy | Low |
| Physical USB keyboard macros | WEKF (Enterprise) / Hook (other) | Medium |
| Safe Mode bypass | Out of scope (physical access) | Accepted |
