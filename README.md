# SiteTrack Construction Manager

**SiteTrack Construction Manager** is an ASP.NET Core MVC (`.NET 10.0`) construction site operations, inventory control, labor (*umubyizi*) payroll, and financial tracking platform built for managing multiple active construction projects, material stock movements, supplier orders, daily worker wages, and site progress reporting.

> **Course:** AUCA `.NET` Final Exam  
> **Student:** Shema Philbert Gasana (`28279`)  
> **Current Version:** `0.20.0`

---

## Key Features Implemented

### 1. Security, Authentication & Granular Permissions
- **Two-Step Email OTP Login (`/Account/Login`, `/Account/VerifyOtp`):** BCrypt password verification (`BCrypt.Net-Next`) followed by 6-digit single-use OTP delivery over Gmail SMTP (`MailKit`), non-blocking background dispatch (`IBackgroundEmailQueue`), and live delivery-status polling.
- **Role & Permission Matrix (`/Users`, `/Permissions`, `/AuditLogs`):**
  - Supports **Admin** and **SiteManager** roles with strict site-level isolation via `IProjectScopeService`.
  - Dynamic policy enforcement (`[RequirePermission(...)]`, `PermissionAuthorizationHandler`) evaluated live against `user_permissions` so permission revocations take effect immediately without requiring re-login.
  - Immutable system-wide audit trail (`audit_logs`) and soft-deletion filters (`ISoftDeletable`) across domain records.

### 2. Projects & Site Manager Assignments (`/Projects`)
- Full CRUD for construction sites (`Planning`, `Ongoing`, `Completed`, `Cancelled`), optional `Budget` tracking, and `ExpectedEndDate >= StartDate` schedule validation.
- Assign/remove active **Site Managers** per site (`project_managers`) and block cancellation or deletion when stock movements or pending worker payments exist.

### 3. Material Catalog, Suppliers & Inventory Engine
- **Catalog & Directory:** `/MaterialCategories`, `/Materials`, and `/Suppliers` with reference prices, category/status filters, supplier purchase history summaries, and referential integrity delete guards.
- **Material Purchases (`/MaterialPurchases`):** Atomic database transactions updating `project_material_stock`, recalculating weighted average unit prices across price variations, emitting `IN` stock movements, and guarding reversals against negative stock.
- **Real-Time Project Stock (`/ProjectStock`):** Live stock balances per site, `Needs Reorder Only` filtering, configurable `MinimumQuantity` thresholds, Admin-only physical `ADJUSTMENT` counts (`CanAdjustStock`), and automated Admin `LowStock` System + Email notifications (`notification_logs`).
- **Daily Material Usage & Immutable Stock Ledger (`/MaterialUsage`, `/StockMovements`):** Deducts usage at weighted average cost (`QuantityUsed <= QuantityAvailable`), prevents over-stock usage, supports safe reversals, and exposes a strictly read-only stock ledger (`/StockMovements`).
- **Inter-Project Transfers (`/MaterialTransfers`):** Atomic site-to-site transfers writing paired `TRANSFER_OUT` and `TRANSFER_IN` movements and updating destination weighted average cost.
- **Material Wastage (`/MaterialWastage`):** Logs material damage/spoilage with JPG/PNG/WEBP/PDF evidence uploads stored under `wwwroot/uploads/wastage/`.

### 4. Labor (*Umubyizi*), Attendance & Wage Payments
- **Workforce Roster (`/WorkerTypes`, `/SiteWorkers`):** Trade classifications with auto-prefilled overridable daily rates and status toggles.
- **Attendance & Bulk Daily Sheet (`/WorkerAttendance`, `/WorkerAttendance/BulkMark`):** Enforces active worker checks and per-project-per-day `(ProjectId, WorkerId, WorkDate)` uniqueness across single and bulk submissions.
- **Wage Payments & Batch Settlement (`/WorkerPayments`):** Enforces a strict 1:1 link to `Present` attendance records (`AttendanceId` unique index), pre-fills `DailyRate` and `AmountOwed`, checks `AmountPaid <= AmountOwed`, and supports `Pending -> Paid` single and batch settlement (`BatchSettle`).

### 5. Site Activities & Daily Site Reports (`/ProjectActivities`, `/DailySiteReports`)
- Log field work milestones with validated `0–100%` progress tracking.
- Submit daily field reports covering work completed, worker headcount, materials consumed summary, challenges, next-day plans, and multi-photo construction progress galleries stored under `wwwroot/uploads/reports/`.

---

## Tech Stack

| Layer | Technology |
| --- | --- |
| Framework | ASP.NET Core MVC (`.NET 10.0`) |
| ORM & Database | Entity Framework Core + `Pomelo.EntityFrameworkCore.MySql` `9.0.0` (XAMPP MariaDB) |
| Security & Auth | Cookie Authentication, `BCrypt.Net-Next` `4.2.0`, Dynamic Permission Policies |
| Email / Notifications | `MailKit` `5.0.0` (Gmail SMTP STARTTLS) + Background Queue (`notification_logs`) |
| Document Tooling | `QuestPDF` `2026.9.2`, `ClosedXML` `0.105.1` |
| UI Assets | Locally vendored Bootstrap 5, Bootstrap Icons, and Chart.js (offline-ready, zero CDN dependencies) |
| Automated Testing | `xUnit` + EF Core `InMemoryDatabase` (`SiteTrack.Tests`) |

---

## Prerequisites

1. **XAMPP (MySQL / MariaDB)** running locally on port `3306`.
2. **Docker Desktop** (used to run the `.NET 10.0` SDK and runtime container configured in [`../docker-compose.yml`](../docker-compose.yml)).
3. Optional: A **Gmail App Password** if you want real OTP and low-stock emails delivered during testing.

---

## Configuration (`appsettings.Development.json`)

The database connection string in [`SiteTrack/appsettings.json`](SiteTrack/appsettings.json) points to XAMPP MariaDB from inside Docker via `host.docker.internal:3306`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=host.docker.internal;Port=3306;Database=site_track_construction_manager_db;Uid=root;Pwd=;SslMode=None;AllowPublicKeyRetrieval=True;"
}
```

For Gmail SMTP OTP delivery, copy [`SiteTrack/appsettings.Example.json`](SiteTrack/appsettings.Example.json) to `SiteTrack/appsettings.Development.json` (git-ignored) and fill in your Gmail address and 16-character App Password:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=host.docker.internal;Port=3306;Database=site_track_construction_manager_db;Uid=root;Pwd=;SslMode=None;AllowPublicKeyRetrieval=True;"
  },
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "EnableSsl": true,
    "Username": "your-gmail-address@gmail.com",
    "Password": "your-16-char-gmail-app-password",
    "FromName": "SiteTrack Construction Manager",
    "FromEmail": "your-gmail-address@gmail.com"
  }
}
```

---

## How to Run the Project

1. **Start XAMPP MySQL** (make sure port `3306` is listening) and **Docker Desktop**.
2. Open a terminal in `d:\Projects\AUCA\Class\Dotnet` (the parent folder containing `docker-compose.yml`).
3. Start the application (EF Core automatically applies pending migrations and runs `DbInitializer.SeedAsync` on startup):

   - **Development watch mode (hot reload):**
     ```powershell
     docker-compose run --rm --service-ports app bash -c "cd /workspace/FinalExam/SiteTrack && dotnet watch run --no-launch-profile"
     ```
   - **Standard run:**
     ```powershell
     docker-compose run --rm --service-ports app bash -c "cd /workspace/FinalExam && dotnet run --project SiteTrack/SiteTrack.csproj --no-launch-profile"
     ```

4. Open the application in your browser:
   - **http://localhost:5000** (or **http://localhost:8080**)

---

## How to Log In (Seeded Accounts & OTP)

`DbInitializer` seeds the following default accounts on first startup:

| Role | Username | Seeded Email | Password | Scope |
| --- | --- | --- | --- | --- |
| **Admin** | `admin` | `philbertshemagasana@gmail.com` | `Admin@123` | Full access to all sites, users, permissions, and settings |
| **SiteManager** | `jmugisha` | `philbert.28279@auca.ac.rw` | `Manager@123` | Restricted strictly to assigned project(s) |
| **SiteManager** | `auwimana` | `auwimana@sitetrack.local` | `Manager@123` | Restricted strictly to assigned project(s) |

### Login Steps
1. Click **Sign In** on the landing page (`/Account/Login`).
2. Enter your **Username or Email** and **Password**.
3. Check the mailbox matching the account's email address for the 6-digit **SiteTrack OTP** code (valid for 10 minutes), enter it on `/Account/VerifyOtp`, and click **Verify & Sign In**.
   - If SMTP credentials are not configured yet in `appsettings.Development.json`, the verification screen reports the exact delivery failure message and logs the attempt in `notification_logs`.

---

## Running Tests & Migrations

From `d:\Projects\AUCA\Class\Dotnet`:

- **Build Solution:**
  ```powershell
  docker-compose run --rm app bash -c "cd /workspace/FinalExam && dotnet build SiteTrack.sln"
  ```
- **Run Full Test Suite (`73` passing xUnit tests as of `v0.20.0`):**
  ```powershell
  docker-compose run --rm app bash -c "cd /workspace/FinalExam && dotnet test SiteTrack.sln"
  ```
- **Apply EF Core Migrations Manually (optional — also runs automatically at startup):**
  ```powershell
  docker-compose run --rm app bash -c "cd /workspace/FinalExam && dotnet ef database update --project SiteTrack/SiteTrack.csproj"
  ```

---

## Repository Structure

```text
FinalExam/
├── SiteTrack.sln
├── VERSION
├── README.md
├── docs/
│   ├── CHANGELOG.md
│   ├── IMPLEMENTATION_PLAN.md
│   ├── design-patterns.md
│   ├── phase-by-phase-plan.md
│   └── schema.sql
├── SiteTrack/                  # ASP.NET Core MVC web application
│   ├── Controllers/
│   ├── Data/                   # SiteTrackDbContext, Migrations, DbInitializer
│   ├── Models/
│   ├── Security/               # PermissionCatalog & dynamic policy handlers
│   ├── Services/               # Auth, Email/Notification, Audit, Inventory, Labor, Uploads
│   ├── ViewModels/
│   └── Views/
└── SiteTrack.Tests/            # xUnit integration & unit tests (EF Core InMemory)
```
