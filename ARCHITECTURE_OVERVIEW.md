# AxioVital V1 — Native Desktop Architecture & Backend Integration

## 1. Role in Dual-Repository System

This repository (`Native_Desktop`) is **Repository 2** of the AxioVital healthcare platform.

- **Owns:** Native Windows desktop application (WinUI 3 / Windows App SDK 1.5 unpackaged), clinical workstation UI, Millennium / PowerChart layouts, patient registration and demographic workflows, Kiosk / Dedicated Workstation lockouts, and desktop packaging.
- **Backend Service:** Connects exclusively over HTTP/HTTPS with **Repository 1** (`Native_Backend`).
- **Operating Modes:**
  1. **Mode A — Local Development:** Connects to local backend at `http://localhost:5000` via `appsettings.Development.json` (active when `DOTNET_ENVIRONMENT=Development`).
  2. **Mode B — Production:** Connects to production backend at `https://www.quantaforze.com` via `appsettings.Production.json` (embedded in production builds).

---

## 2. Desktop Security & Architectural Rules

1. **No Direct Database Access:** The desktop client connects ONLY through the REST API over HTTPS. It never contains database connection strings or database credentials.
2. **Authoritative Server Validation:** All authentication, patient validation, MRN assignment, and permissions are enforced by the backend API.
3. **Zero Silent Bypass:** In all environments, clinical login requires real credential verification through `/api/v1/auth/login`. If the server is offline or credentials are invalid, an actionable error is shown.
4. **Environment Isolation:** A production build never falls back to localhost or mock fixtures.

---

## 3. Desktop Application Entrypoint & Startup

- **`App.xaml.cs`:** Initializes Serilog file logging, loads hierarchical `appsettings.json` + `appsettings.{env}.json` based on `DOTNET_ENVIRONMENT`, configures dependency injection container, and launches `MainWindow`.
- **`ApiClient` (`Services/ApiClient.cs`):** Manages `HttpClient` with configured `Api:BaseUrl` and injects JWT Bearer tokens on authorized requests.
- **`AuthenticationService` (`Services/AuthenticationService.cs`):** Coordinates login via `/api/v1/auth/login`, manages token state, and raises session expiration events.
- **`PatientClientService` (`Services/PatientClientService.cs`):** Communicates with `/api/v1/patients` for patient search, demographic retrieval, and record creation.

---

## 4. Local Development & Testing Commands

```powershell
# 1. Restore & build desktop application
dotnet restore AxioVital.Native.Frontend.sln
dotnet build AxioVital.Native.Frontend.sln

# 2. Run automated test suite (53 tests)
dotnet test tests/AxioVital.Desktop.Tests/AxioVital.Desktop.Tests.csproj

# 3. Launch desktop app in development mode
.\scripts\run_desktop.bat
```

---

## 5. Production Release Packaging

```powershell
# Package standalone production single-file binary pointing to https://www.quantaforze.com
powershell -ExecutionPolicy Bypass -File .\scripts\package-desktop-prod.ps1 -ApiUrl "https://www.quantaforze.com" -Platform x64
```
Output executable is generated at: `dist\desktop-production-x64\AxioVital.Desktop.exe`.
