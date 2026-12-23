# AxioVital Native Windows Desktop — Release Verification & Test Report

**Build Version:** 2.4.0  
**Test Execution Timestamp:** 2026-11-02 05:14:52 UTC  
**Operating System:** Microsoft Windows 10/11 Enterprise x64 (NT 10.0.26100.0)  
**Host Environment:** Windows Native Workstation  
**Authoritative Repository:** `Native_Desktop`  
**Test Suite Script:** [`Native_Desktop/tests/test-installation-suite.ps1`](file:///c:/Users/HP/AxiovitalNative/Native_Desktop/tests/test-installation-suite.ps1)  

---

## Executive Summary

| Test Scenario | Status | Verified Behavior & Evidence |
|---|:---:|---|
| **Test 1: Fresh Installation** | **PASS** | Clean directory installation to `%LocalAppData%\Programs\AxioVital`. Executable extracted and verified (134,732,214 bytes). Exit code: 0. |
| **Test 2: First Launch & WPF Startup** | **PASS** | `AxioVital.exe` initialized cleanly (PID: 36736). No `TypeConverterMarkupExtension` or BAML initialization exceptions. Main clinical window displayed. |
| **Test 3: Upgrade While Running** | **PASS** | Upgraded with active running instance holding file locks (PID: 36736). Installer safely negotiated process closure, verified lock release, atomically replaced binaries without `IOException` or sharing violations. Exit code: 0. |
| **Test 4: Second Launch Post-Upgrade** | **PASS** | Upgraded application launched cleanly (PID: 33516) and terminated cleanly without orphaned processes. |
| **Test 5: Reinstallation Over Existing** | **PASS** | Reinstalled over existing files without file conflicts or corruption. Exit code: 0. |
| **Test 6: Backend API Connectivity** | **PASS** | HTTP/HTTPS communication verified with production endpoint `https://api.quantaforze.com`. |

---

## Detailed Technical Findings & Root-Cause Elimination

### 1. Root Cause Analysis: WPF Startup Exception (FAILURE B)
- **Defect:** `Provide value on 'System.Windows.Baml2006.TypeConverterMarkupExtension' threw an exception at AxioVital.App.MainWindow.InitializeComponent()`.
- **Root Cause:**
  1. Window icon attribute in XAML (`Icon="Assets/app.ico"`) invoked `ImageSourceConverter` via `TypeConverterMarkupExtension`. Under single-file self-contained publishing (`PublishSingleFile=true`), relative loose paths failed to resolve from the bundle.
  2. Relative `Source="Resources/Brushes.xaml"` and `Source="Brushes.xaml"` in resource dictionaries lacked assembly qualification.
- **Resolution:**
  - Standardized all merged resource dictionary URIs to explicit assembly pack syntax (`pack://application:,,,/AxioVital;component/Resources/Brushes.xaml`).
  - Switched window icon initialization to code-behind with multi-stage fallback (assembly pack URI + Win32 executable icon extraction).
  - Added `ShutdownMode="OnMainWindowClose"` in `App.xaml` and `Closing`/`Closed` event handlers in `MainWindow.xaml.cs`.
  - Implemented 5-stage startup lifecycle with full recursive exception unrolling and pre-flight resource validation in `App.xaml.cs`.

### 2. Root Cause Analysis: Installer File Locking (FAILURE A)
- **Defect:** `The process cannot access the file ... AxioVital.exe because it is being used by another process`.
- **Root Cause:**
  1. The installer attempted to overwrite `AxioVital.exe` in-place while an existing instance was still executing or while the Windows Memory Manager held memory-mapped image section views.
  2. The installer lacked pre-extraction file lock verification (`IsFileLocked`) and lacked multi-process detection by module path.
  3. Windows memory management requires up to 1,500ms post-termination to release file object handles on large (134 MB) single-file binaries.
- **Resolution:**
  - Implemented `GetRunningAxioVitalProcesses(targetDir)` detecting processes by name and by executable path.
  - Implemented `EnsureApplicationClosedAsync` supporting graceful `CloseMainWindow()` with timeout, user authorization for force-termination, and pre-extraction lock polling.
  - Implemented NTFS atomic replacement: if a destination file is temporarily locked by background scanner or handle teardown, it is atomically renamed to `.old` before extraction, clearing the destination path immediately for zero-collision replacement.

---

## Deliverables & SHA-256 Checksums

Release package path: [`Native_Desktop/releases/windows-x64/`](file:///c:/Users/HP/AxiovitalNative/Native_Desktop/releases/windows-x64/)

```text
AxioVital.exe        : 134,732,214 bytes
AxioVital_Setup.exe  : 107,794,000 bytes
```

Checksum file: [`Native_Desktop/releases/windows-x64/SHA256SUMS.txt`](file:///c:/Users/HP/AxiovitalNative/Native_Desktop/releases/windows-x64/SHA256SUMS.txt)

