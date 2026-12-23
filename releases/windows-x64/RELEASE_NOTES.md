# AxioVital Native Windows Desktop — Release v2.4.0 (Build 2026.11)

## Executive Overview
AxioVital Native Windows Desktop v2.4.0 is a pure C# / .NET Windows desktop application with a native Windows Presentation Foundation (WPF) user interface, delivering healthcare clinical dashboards, patient management, electronic health records (EHR), and dedicated healthcare kiosk capabilities without embedded browsers, WebView2, or Electron shells.

---

## Key Highlights & Critical Fixes

### 1. Permanent Elimination of WPF Startup Exception
- **Issue:** Startup failure with `TypeConverterMarkupExtension` during BAML initialization in `MainWindow.InitializeComponent()`.
- **Root Cause:** Direct relative path resolution in XAML for window icons and loose pack URIs under single-file publish bundles (`PublishSingleFile=true`).
- **Correction:**
  - Standardized all application and style resource dictionary references to assembly-qualified pack URIs (`pack://application:,,,/AxioVital;component/Resources/Brushes.xaml`).
  - Switched window icon initialization to code-behind with multi-stage resolution (pack URI + Win32 executable icon fallback).
  - Implemented 5-stage application startup lifecycle with full recursive exception unrolling and pre-flight XAML resource validation in `App.xaml.cs`.

### 2. Elimination of Windows Installer Executable Locking
- **Issue:** `The process cannot access the file ... AxioVital.exe because it is being used by another process` during installation or upgrade.
- **Root Cause:** Overwriting active executables in-place without verifying file lock release and without offering graceful shutdown or user authorization.
- **Correction:**
  - Implemented multi-process identification by process name and full executable module path.
  - Added interactive and silent lifecycle management with graceful window closure (`CloseMainWindow`), timeout backoff, and user authorization for force-closure.
  - Implemented atomic pre-extraction file lock verification (`IsFileLocked`) preventing partial file overwrites.

### 3. Dual-Repository Enforcement
- All desktop code, projects, tests, installers, and build scripts reside exclusively inside `Native_Desktop/`.
- Prohibited root-level directories (`AxioVital.Native`) are rejected by automated pre-flight guards.

---

## Technical Specifications
- **Operating System:** Microsoft Windows 10 (Build 19041+) / Windows 11 (x64)
- **Runtime:** .NET LTS (Self-contained single-file executable, no separate runtime install needed)
- **Framework:** Windows Presentation Foundation (WPF)
- **Target Architecture:** `win-x64`
- **Packaging:** Self-contained executable `AxioVital.exe` & Standalone Installer `AxioVital_Setup.exe`

