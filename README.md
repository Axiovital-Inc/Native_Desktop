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
│   ├── appsettings.json             # Default API configuration (https://www.quantaforze.com)
│   ├── appsettings.Development.json # Development API configuration (http://localhost:5000)
│   ├── appsettings.Staging.json     # Staging API configuration (https://staging.quantaforze.com)
│   └── appsettings.Production.json  # Production API configuration (https://www.quantaforze.com)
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
Local development automatically reads `appsettings.Development.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug"
    }
  },
  "Api": {
    "BaseUrl": "http://localhost:5000"
  }
}
```
For production builds, `appsettings.Production.json` routes to `https://www.quantaforze.com`.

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

AxioVital Native Desktop supports operating as a dedicated, locked-down hospital workstation (EHR/Clinical Kiosk) on Windows 10/11 Enterprise, IoT Enterprise, Pro, and Home.

**Architecture: Existing Session Shell Replacement.** AxioVital does NOT create a separate Windows user account. The existing designated operator session becomes the protected environment by replacing Explorer.exe with the AxioVital Supervisor as the shell. No user switching is required.

> **Safety Notice:** Kiosk mode is an explicit deployment mode and is **never** enabled automatically during development. A separate administrator account remains completely unaffected and accessible via RDP or Safe Mode.

### 1. Enabling Kiosk Mode

#### Via PowerShell (Recommended):
```powershell
# Run PowerShell as Administrator — targets the current user:
scripts\kiosk\enable_axiovital_kiosk.ps1

# Or specify a different existing operator account:
scripts\kiosk\enable_axiovital_kiosk.ps1 -OperatorUser "ClinicOperator"
```

#### Via GUI Installer:
Run `AxioVitalSetup.exe` as Administrator, select **Dedicated Healthcare Kiosk Mode**, specify the existing operator account, and complete the wizard.

#### Via Silent Deployment:
```cmd
AxioVitalSetup.exe --mode kiosk --operator-user ClinicOperator --silent
```

### 2. Protected In-App Maintenance Console
Authorized biomedical and clinical IT personnel can access workstation diagnostics and maintenance controls from within the running application:
1. Press **`Ctrl + Shift + M`** on the workstation keyboard.
2. Enter the authorized maintenance credential.
3. Access real-time system diagnostics, test API connectivity, restart the application, or execute a controlled session exit.

### 3. Administrative Recovery
Since the operator session has no Explorer shell, administrator recovery must use one of:
1. **Remote Desktop (RDP):** Connect from another machine using the admin account.
2. **Safe Mode:** Boot into Safe Mode where shell overrides are ignored.
3. **Ctrl+Alt+Delete:** If "Switch User" is visible (depends on policy enforcement), switch to the admin account.

### 4. Disabling Kiosk Mode (Administrator Rollback)
```powershell
# Run PowerShell as Administrator (from admin session or Safe Mode):
scripts\kiosk\disable_axiovital_kiosk.ps1
```
This restores Explorer.exe as the shell, removes all lockdown policies, and preserves the operator account.

### 5. Running the 32-Point Verification Audit
```powershell
scripts\verification\verify_axiovital_kiosk.ps1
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

