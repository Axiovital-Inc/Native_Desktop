# AxioVital Native — Frontend Repository

> **Important Architecture Notice:**  
> This repository contains the AxioVital Native Windows client. It does not contain or deploy the AxioVital backend.

AxioVital Native Desktop is a high-performance clinical EHR application built with **WinUI 3 (Windows App SDK)** and **.NET 9**, designed for modern hospital environments and point-of-care clinical workflows.

---

## Architecture Overview

```
AxioVital Native Windows Client (WinUI 3 / .NET 9)
├── Views (XAML / Controls / Flyouts / Modern Clinical Dashboards)
├── ViewModels (MVVM CommunityToolkit)
├── Services (Navigation, Authentication, Logging)
├── Services/ApiClient (HTTP REST Client)
└── Models/Contracts (Client-Side DTO Contracts)
         │
         │ HTTPS (JSON / REST API)
         ▼
AxioVital REST API Backend (Hosted independently on AWS / On-Prem)
```

- **Clean Boundary:** The client communicates strictly with the backend API over HTTPS.
- **No Direct Infrastructure Access:** The desktop client never connects directly to PostgreSQL, Redis, MinIO/S3, or Kafka brokers. All operations are mediated through authenticated backend REST APIs.
- **Client-Side Contracts:** All DTOs are owned by the client contract layer, matching the backend's authoritative public API specifications without requiring backend source code to build.

---

## Technology Stack

- **Framework:** .NET 9 (`net9.0-windows10.0.19041.0`)
- **UI Platform:** WinUI 3 (Windows App SDK 1.6)
- **Architecture Pattern:** MVVM with `CommunityToolkit.Mvvm` 8.4
- **Installer:** Self-extracting Windows Forms single-file installer (`AxioVital-Setup.exe`)
- **Logging:** Serilog with rolling daily local audit log files
- **Configuration:** `Microsoft.Extensions.Configuration` supporting environment-specific `appsettings.json`

---

## Build & Runtime Requirements

### Supported Operating Systems
- Windows 10 (Build 19041 / 2004 or newer)
- Windows 11 (All editions)
- Architectures: `x64`, `ARM64`

### Required Developer Tools
1. **Windows 10/11** operating system.
2. **.NET 9 SDK** (version 9.0.100 or newer).
3. **Windows 10/11 SDK** (Build 10.0.22621.0 or newer for `makepri.exe` indexing).
4. *(Optional)* Visual Studio 2022 (version 17.12+) with:
   - *.NET Desktop Development* workload
   - *Windows App SDK C# Templates*

To automatically verify your Windows developer setup:
```powershell
powershell -ExecutionPolicy Bypass -File ./tools/dev-setup.ps1
```

---

## Solution Structure

```
axiovital-native-frontend/
├── AxioVital.Desktop/               # WinUI 3 clinical client application
│   ├── Views/                       # Clinical pages, tabs, flyouts, and dialogs
│   ├── ViewModels/                  # MVVM view models
│   ├── Services/                    # API client, auth service, navigation
│   │   └── Contracts/               # Client DTO models (LoginRequest, AuthResponse)
│   ├── Models/                      # Client UI state & clinical display models
│   ├── Controls/                    # Custom UI controls & demographic banners
│   ├── Widgets/                     # Clinical popups & medication lists
│   ├── Resources/                   # Global XAML styling & brushes
│   ├── Assets/                      # Logos, icons, branding
│   ├── appsettings.json             # Default API configuration
│   ├── appsettings.Development.json # Local dev API configuration (http://localhost:5000)
│   └── appsettings.Production.json  # Production AWS API configuration (https://api.axiovital.health)
├── axiovital-installer/             # Standalone installer wizard (WinForms)
├── tests/
│   └── AxioVital.Desktop.Tests/     # Client unit & contract serialization tests
├── scripts/
│   ├── build-desktop.ps1            # Proven WinUI 3 PRI indexing & publish script
│   ├── run-desktop.ps1              # Launch script with automatic SmartScreen unblock
│   ├── run-desktop.bat              # 1-click batch launcher
│   ├── AxioVital.bat                # Standalone runtime launcher
│   └── package-desktop-prod.ps1     # Production client distribution packager
├── tools/
│   └── dev-setup.ps1                # Developer environment validation script
├── .github/workflows/               # GitHub Actions CI/CD workflows
├── Directory.Build.props            # Central MSBuild properties
├── Directory.Build.targets          # WinUI 3 standalone packaging MSBuild targets
├── Directory.Packages.props         # Central Package Management (CPM)
└── AxioVital.Native.Frontend.sln    # Dedicated frontend Visual Studio solution
```

---

## Getting Started & Local Development

### 1. Restore Dependencies
```powershell
dotnet restore AxioVital.Native.Frontend.sln
```

### 2. Configure Backend API Endpoint
Edit `AxioVital.Desktop/appsettings.json` or create `appsettings.Development.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  },
  "Api": {
    "BaseUrl": "https://localhost:5001"
  }
}
```

### 3. Build & Run Desktop Application
Run the build script to index PRI resources and launch:
```powershell
powershell -ExecutionPolicy Bypass -File ./scripts/run-desktop.ps1
```
Or build directly via the standalone build pipeline:
```powershell
powershell -ExecutionPolicy Bypass -File ./scripts/build-desktop.ps1 -Configuration Release -RuntimeId win-x64
```

---

## Automated Testing

Execute the frontend client test suite:
```powershell
dotnet test tests/AxioVital.Desktop.Tests/AxioVital.Desktop.Tests.csproj --configuration Release
```

---

## Production Packaging & Installer Creation

To generate a production-ready package pointing to a specific AWS Application Load Balancer endpoint:
```powershell
powershell -ExecutionPolicy Bypass -File ./scripts/package-desktop-prod.ps1 `
    -ApiUrl "https://api.axiovital.health" `
    -Platform "x64"
```

To compile the self-contained standalone installer (`AxioVital-Setup.exe`):
```powershell
powershell -ExecutionPolicy Bypass -File ./scripts/build-desktop.ps1 -Configuration Release
```
This generates:
- `AxioVital.Desktop.exe` under `AxioVital.Desktop/bin/publish/`
- `AxioVital-Setup.exe` in the repository root for distribution to clinical staff workstations.

---

## Enterprise Healthcare Kiosk / Dedicated Workstation Mode

AxioVital Native Desktop supports operating as a dedicated, locked-down hospital workstation (EHR/Clinical Kiosk) on Windows 10/11 Enterprise, IoT Enterprise, and Pro.

When signed in as the dedicated operator user (`AxioVital-Operator`), Windows replaces the default shell with AxioVital, enforcing full-screen borderless presentation, controlled auto-restart, and blocking access to File Explorer, Settings, Task Manager, Command Prompt, PowerShell, Windows Terminal, unauthorized browsers, and arbitrary executables.

> **Safety Notice:** Kiosk mode is an explicit deployment mode and is **never** enabled automatically during development. Administrator accounts remain completely unaffected and accessible via `Ctrl + Alt + Delete`.

### 1. Enabling Kiosk Mode

#### Via GUI Installer:
Run `AxioVitalSetup.exe` as Administrator, select **Dedicated Healthcare Kiosk Mode**, and complete the wizard.

#### Via Silent Deployment:
```cmd
AxioVitalSetup.exe --mode kiosk --kiosk-user AxioVital-Operator --silent
```

#### Via PowerShell Manager:
```powershell
# Run PowerShell as Administrator
cd "C:\Program Files\AxioVital\AxioVital.Desktop\scripts\kiosk"
.\AxioVitalKioskManager.ps1 -Action Enable -KioskUser "AxioVital-Operator" -ExePath "C:\Program Files\AxioVital\AxioVital.Desktop\AxioVital.Desktop.exe"
```

### 2. Protected In-App Maintenance Console
Authorized biomedical and clinical IT personnel can access workstation diagnostics and maintenance controls from within the running application:
1. Press **`Ctrl + Shift + M`** on the workstation keyboard.
2. Enter the authorized maintenance credential.
3. Access real-time system diagnostics, test API connectivity, restart the application, or execute a controlled session exit.

### 3. Administrative Escape & Emergency IT Recovery
1. Press **`Ctrl + Alt + Delete`** on the workstation.
2. Click **Switch user** (or **Sign out**).
3. Sign in using an authorized Administrator account (`.\AxioVital-Admin`).
4. The administrator receives a full, unrestricted Windows desktop for maintenance.

### 4. Disabling Kiosk Mode (Administrator Rollback)
```powershell
# Run PowerShell as Administrator
cd "C:\Program Files\AxioVital\AxioVital.Desktop\scripts\kiosk"
.\AxioVitalKioskManager.ps1 -Action Disable -KioskUser "AxioVital-Operator"
```
Or via the installer executable:
```cmd
AxioVitalSetup.exe --disable-kiosk --kiosk-user AxioVital-Operator
```

### 5. Running the 25-Point Verification Audit
```powershell
.\Test-AxioVitalKiosk.ps1 -KioskUser "AxioVital-Operator" -BackendApiUrl "http://localhost:5001"
```

For detailed architectural, compatibility, and HIPAA compliance documentation, see:
- [01-windows-enterprise-kiosk-architecture.md](docs/kiosk/01-windows-enterprise-kiosk-architecture.md)
- [02-windows-compatibility-matrix.md](docs/kiosk/02-windows-compatibility-matrix.md)
- [03-administrative-runbook.md](docs/kiosk/03-administrative-runbook.md)
- [04-security-controls-hipaa.md](docs/kiosk/04-security-controls-hipaa.md)
- [05-kiosk-verification-matrix.md](docs/kiosk/05-kiosk-verification-matrix.md)

---

## Security & Secrets Policy

1. **Zero Backend Secrets:** The desktop client repository must never contain database connection strings, AWS credentials, KMS keys, JWT private signing keys, or MinIO admin credentials.
2. **Token Security:** Authentication tokens (JWT) received from the backend are retained in memory during the active clinical session and cleared on logout or application termination.
3. **TLS Enforcement:** All communication with the backend is strictly TLS 1.2 / TLS 1.3 encrypted.

