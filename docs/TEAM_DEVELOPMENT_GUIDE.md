# AxioVital V1 — Team Development & Release Guide

## Dual-Repository Setup Guide for Engineering Team

AxioVital is architected across two dedicated repositories:
- `Native_Backend`: ASP.NET Core 9 Clean Architecture API & PostgreSQL persistence.
- `Native_Desktop`: Native WinUI 3 (Windows App SDK unpackaged) healthcare workstation desktop application.

---

## Operating Modes

### Mode A — Local Development
- **Frontend Target:** Native desktop application running locally on Windows.
- **Backend Target:** Local ASP.NET Core API at `http://localhost:5000` (`appsettings.Development.json`).
- **Database:** Local PostgreSQL 16 container (`localhost:5432`) or In-Memory fallback (`"Database:UseInMemory": true`).
- **Authentication:** Real server-side Argon2id hashing and JWT Bearer tokens with seeded clinical accounts:
  - `admin@axiovital.local` / `DevAdmin!2026#Secure` (System Administrator)
  - `provider@axiovital.local` / `DevProvider!2026#` (Dr. Alex Vance, Physician)
  - `operator@axiovital.local` / `DevOperator!2026#` (Clinical Operator)
- **Patient Data:** Seeded real test patients (David Anderson `AVX-100245`, Eleanor Vance `AVX-100246`) + dynamic new registrations.

### Mode B — Production Release
- **Frontend Target:** Installed native desktop package pointing to `https://api.quantaforze.com` (`appsettings.Production.json`).
- **Backend Target:** AWS ECS Fargate cluster with Application Load Balancer at `https://api.quantaforze.com`.
- **Database:** AWS RDS PostgreSQL Multi-AZ with KMS CMK encryption and Redis 7 ElastiCache.
- **Security:** Zero hardcoded secrets, TLS 1.3 enforced, no bypasses, real user accounts with Argon2id credentials.

---

## Prerequisites
- Windows 10/11 x64
- .NET 9 SDK (installed at `%LOCALAPPDATA%\Microsoft\dotnet`)
- Optional for local containerized persistence: Docker Desktop (PostgreSQL 16 & Redis 7)

---

## Step-by-Step Developer Workflow

### 1. Backend Setup & Startup
```powershell
# Open terminal in Native_Backend
cd Native_Backend

# Restore and run tests
dotnet restore AxioVital.Native.Backend.sln
dotnet test AxioVital.Native.Backend.sln -c Release

# Start backend in Development mode
dotnet run --project AxioVital.Api
```
The API is live at `http://localhost:5000` and Swagger is available at `http://localhost:5000/swagger`.

### 2. Frontend Setup & Startup
```powershell
# Open terminal in Native_Desktop
cd Native_Desktop

# Restore, build, and run tests
dotnet restore AxioVital.sln
dotnet test AxioVital.sln -c Release

# Build native executable and installer
powershell -ExecutionPolicy Bypass -File .\build-desktop.ps1
```

### 3. Integrated Flow Verification
1. Desktop application launches with the Millennium / PowerChart login window.
2. Select `admin@axiovital.local (System Administrator)` or type credentials.
3. Click "OK" (or press Enter).
4. The client authenticates via `POST http://localhost:5000/api/v1/auth/login`, receives a valid JWT token, and opens the main clinical dashboard.
5. In Patient Directory, click "+ New Patient" (or press F9) to register a new patient.
6. Submit the patient demographics: the backend assigns a unique MRN (`AVX-XXXXXX`) and persists the patient.
7. Restart the desktop app or backend: the patient record remains persistent.

---

## Production Release Workflow

### Packaging Desktop for Production
```powershell
cd Native_Desktop
powershell -ExecutionPolicy Bypass -File .\scripts\package-desktop-prod.ps1 -ApiUrl "https://api.quantaforze.com" -Platform x64
```
Artifact generated: `dist\desktop-production-x64\AxioVital.Desktop.exe`.
This binary is preconfigured with `https://api.quantaforze.com`, includes all PRI resources, and does not contain development secrets or localhost fallbacks.
