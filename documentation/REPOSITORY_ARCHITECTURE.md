# AxioVital Repository Architecture & Engineering Guide

## 1. Architectural Model & Repository Responsibilities

AxioVital follows a strict **Dual-Repository Architecture**:

```
AxioVital-Workspace/
├── Native_Backend/              --> Authoritative Backend Repository
│   ├── AxioVital.Api/           --> ASP.NET Core Web API (Port 5055)
│   ├── AxioVital.Application/   --> Clinical workflows & application logic
│   ├── AxioVital.Domain/        --> Healthcare entities & domain rules
│   ├── AxioVital.Infrastructure/--> EF Core, PostgreSQL, AWS KMS, DPAPI
│   └── tests/                   --> Backend integration and unit test suites
│
└── Native_Desktop/              --> Authoritative Windows Desktop Repository
    ├── AxioVital.sln            --> Authoritative Visual Studio Desktop Solution
    ├── src/
    │   ├── AxioVital.App/            --> Pure .NET WPF Desktop Application (AxioVital.exe)
    │   ├── AxioVital.Application/    --> Typed contracts, DTOs & service interfaces
    │   ├── AxioVital.Domain/         --> Desktop domain models & clinical entities
    │   └── AxioVital.Infrastructure/ --> Typed HttpClient, DPAPI auth token vault, Serilog
    ├── tests/
    │   └── AxioVital.Tests/          --> Automated desktop unit & security test suite (10/10 tests)
    ├── Installer/                    --> Standalone Windows Installer (AxioVital_Setup.exe)
    ├── scripts/                      --> Dedicated Healthcare Kiosk lifecycle & maintenance scripts
    ├── documentation/                --> Repository, architectural, and security documentation
    ├── artifacts/                    --> Release deliverables (AxioVital.exe, AxioVital_Setup.exe)
    └── dist/                         --> Local publish output directory
```

---

## 2. Desktop Solution Location

- **Authoritative Solution Path:** [`Native_Desktop/AxioVital.sln`](file:///c:/Users/HP/AxiovitalNative/Native_Desktop/AxioVital.sln)
- **Target Runtime:** .NET 9 LTS Windows (`net9.0-windows` / `win-x64`)
- **UI Framework:** Pure Windows Presentation Foundation (WPF) with modern Fluent Dark theme. Zero browser embedding, zero WebView2, zero Electron wrappers.

---

## 3. Backend Connection Architecture

- The desktop client connects to the backend API via a strongly typed `HttpClient` service implementation (`ApiClient` and `PatientClientService`).
- **Production Endpoint:** `https://api.quantaforze.com` (configurable via `appsettings.json` and `AXIOVITAL_` environment variables).
- **Authentication:** JWT Bearer tokens encrypted locally in the current user's DPAPI vault (`session.vault` under `%LocalAppData%\AxioVital\Security\`).
- **Offline / Staging Resilience:** Gracefully falls back to local clinical session models if offline or operating during transient network partitions.

---

## 4. Desktop Build Procedure

To build the native solution from the desktop repository root:

```powershell
Set-Location "c:\Users\HP\AxiovitalNative\Native_Desktop"

# 1. Restore all dependencies
dotnet restore .\AxioVital.sln

# 2. Compile release configuration
dotnet build .\AxioVital.sln -c Release

# 3. Execute automated test suites
dotnet test .\AxioVital.sln -c Release --no-restore
```

---

## 5. Windows Installer Generation & Master Pipeline

The master pipeline script automates the complete test, publish, package, and installer generation cycle:

```powershell
powershell -ExecutionPolicy Bypass -File .\build-desktop.ps1
```

### Pipeline Steps:
1. **Pre-flight Cleanup:** Safely closes running `AxioVital` instances to release Windows file locks.
2. **Package Restore:** Restores all project dependencies.
3. **Automated Verification:** Executes the unit test suite (`AxioVital.Tests`).
4. **Single-File Native Publish:** Publishes self-contained `AxioVital.exe` (134 MB) with native runtime libraries bundled.
5. **Payload Compression:** Compresses the published application package into `Installer\AxioVitalPayload.zip`.
6. **Installer Compilation:** Builds `AxioVital_Setup.exe` with active process detection, resilient file retry, and optional UAC elevation.
7. **Artifact Synchronization:** Copies deliverables to `Native_Desktop\dist\` and `Native_Desktop\artifacts\`.

---

## 6. Release Artifact Locations

| Artifact | Primary Release Path | Standalone Installer Path |
|---|---|---|
| **Native Workstation Executable** | `Native_Desktop/dist/AxioVital.exe` | `Native_Desktop/artifacts/AxioVital.exe` |
| **Windows Setup Installer** | `Native_Desktop/dist/AxioVital_Setup.exe` | `Native_Desktop/artifacts/AxioVital_Setup.exe` |

---

## 7. Installation Features
- **Standard Clinical Workstation:** Installs to `%LocalAppData%\Programs\AxioVital` without requiring administrative rights.
- **Dedicated Kiosk Mode:** Enforces OS lockdown for operator user accounts while preserving administrative recovery.
- **Auto-Update Safety:** Automatically terminates running instances and applies updates cleanly without file lock errors.
- **Omnibox Global Search:** Accessible system-wide via **Ctrl+Space** or **Ctrl+F**.

