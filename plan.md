# Project Plan: SiteTrack Construction Manager (ASP.NET Core MVC)

> **Status:** Draft under `/grill-me` review  
> **Student:** Shema Philbert Gasana (ID: 28279)  
> **Sources:**  
> - [ASP.net_student guide.pdf](file:///d:/Projects/AUCA/Class/Dotnet/final%20exam/ASP.net_student%20guide.pdf) (Tech Stack, Architecture & Rubric)  
> - [28279 - SiteTrack - Project specifications.pdf](file:///d:/Projects/AUCA/Class/Dotnet/final%20exam/28279%20-%20SiteTrack%20-%20Project%20specifications.pdf) (Functional & Domain Requirements; tech stack overridden by Student Guide)

---

## 1. Problem & Purpose
SiteTrack Construction Manager helps construction companies manage multiple active project sites from a single centralized web application. It solves three common on-site problems:
1. **Untracked material consumption** — tracks purchases, per-project stock levels, weighted average unit prices, daily usage, and an immutable stock movement audit trail (`IN`, `OUT`, `ADJUSTMENT`).
2. **Poor multi-site visibility** — gives Administrators cross-project oversight while scoping Site Managers strictly to their assigned projects.
3. **Informal daily labor payments** — tracks daily workers (*umubyizi*), daily attendance per project, and daily wage payments with strict 1:1 enforcement that no payment can exist without a `PRESENT` attendance record.

---

## 2. Target Tech Stack (Aligned with Student Guide)
*(Overrides the PostgreSQL / REST-only / ActiveMQ-RabbitMQ stack from the original SRS.)*

- **Framework:** ASP.NET Core MVC (`.NET 10.0`, C#, Razor Views `.cshtml` with Tag Helpers, separate `Models`, `ViewModels`, `Views`, `Controllers`, `Data`, and `Services` folders; `HomeController` default route `{controller=Home}/{action=Index}/{id?}` showing project intro when signed out and Dashboard when signed in; `[DataAnnotations]` directly on entity Models & ViewModels)
- **Database:** Local **XAMPP MySQL / MariaDB** (`site_track_construction_manager_db`) running on the laptop at port `3306`, accessed from the Docker `.NET 10.0` container via `host.docker.internal:3306` (directly visible in phpMyAdmin for the lecturer)
- **Data Access:** Entity Framework Core with Pomelo (`Pomelo.EntityFrameworkCore.MySql`) + EF Core migrations & parameterized LINQ queries, configured via `appsettings.json`
- **UI & Frontend:** Shared `_Layout.cshtml`, Bootstrap 5, **mobile-first responsiveness** across tables/cards/forms, Chart.js analytics, validation feedback (`DataAnnotations` + `ModelState` + `TempData` toast/alerts), and optional PWA/IndexedDB offline entry queue — strictly governed by [docs/design-patterns.md](file:///d:/Projects/AUCA/Class/Dotnet/final%20exam/docs/design-patterns.md) and the `sitetrack-ui-design` skill
- **Tooling & Runtime:** **Docker-only toolchain** (`docker-compose.yml` / `dotnet.ps1` container for `.NET 10.0`, EF Core, MySQL/MariaDB, tests, and any supporting services) running on port `5000`
- **Authentication & Authorization:** Cookie-based ASP.NET Core MVC authentication (`Admin`, `SiteManager` roles + **granular permission claims/policies**) + **real Email OTP verification** sent via SMTP (DB-backed expiry & single-use enforcement)
- **Notifications & Scheduling:** In-process `INotificationService` dispatching real Email OTPs and low-stock/task-deadline alerts via **Gmail SMTP (`smtp.gmail.com:587`)** using `MailKit` (credentials in env vars / git-ignored `appsettings.Development.json`), persisting to `notification_logs`, plus `IHostedService` **automated scheduled reports** & deadline checks
- **Report Exports:** **PDF (`QuestPDF`), Excel (`.xlsx` via `ClosedXML`), and CSV** generated server-side from MVC controller actions (running on port `5000`)
- **Workflow & Tooling:** Git branching + Semantic Versioning (`VERSION`, `docs/CHANGELOG.md`), `phase-by-phase` implementation plan, xUnit/integration tests, and a 3–5 page final submission report.

---

## 3. Target Users & Roles
- **Administrator (`Admin`)**: Full system access across all projects. Manages users, projects, Site Manager assignments, material categories, materials, stock adjustments, worker types, workers, cross-project reports, and system notifications.
- **Site Manager (`SiteManager`)**: Scoped strictly to assigned projects (`project_managers`). Records material purchases, daily material usage, daily site activities, daily worker attendance, and worker wage payments for assigned projects.

---

## 4. Core Domain Entities (16 Tables)
1. `users` — `id, full_name, username, email, password, role, phone, status, created_at, updated_at`
2. `projects` — `id, project_name, location, description, start_date, expected_end_date, status, created_by, created_at, updated_at`
3. `project_managers` — `id, project_id, user_id, assigned_date, status, created_at, updated_at` (Many-to-Many join)
4. `material_categories` — `id, category_name, description, created_at, updated_at`
5. `materials` — `id, category_id, material_name, unit, current_price, description, status, created_at, updated_at`
6. `material_purchases` — `id, project_id, material_id, quantity, unit_price, total_price, supplier_name, purchase_date, recorded_by, created_at, updated_at`
7. `project_material_stock` — `id, project_id, material_id, quantity_available, minimum_quantity, average_unit_price, created_at, updated_at` (`UNIQUE(project_id, material_id)`)
8. `material_stock_movements` — `id, project_id, material_id, movement_type, quantity, unit_price, total_price, movement_date, description, reference_type, reference_id, recorded_by, created_at, updated_at` (Read-only audit log: `IN`, `OUT`, `ADJUSTMENT`)
9. `material_usage` — `id, project_id, material_id, quantity_used, unit_price, total_cost, usage_date, activity_description, recorded_by, created_at, updated_at`
10. `project_activities` — `id, project_id, activity_title, activity_description, activity_date, progress_percentage, recorded_by, created_at, updated_at` (`0 <= progress_percentage <= 100`)
11. `worker_types` — `id, type_name, default_daily_rate, description, created_at, updated_at`
12. `site_workers` — `id, worker_type_id, full_name, phone, daily_rate, status, created_at, updated_at`
13. `worker_attendance` — `id, project_id, worker_id, work_date, attendance_status, work_description, recorded_by, created_at, updated_at` (`UNIQUE(project_id, worker_id, work_date)`)
14. `worker_payments` — `id, project_id, worker_id, attendance_id, work_date, daily_rate, amount_owed, amount_paid, payment_status, paid_by, notes, created_at, updated_at` (`UNIQUE(attendance_id)`, 1:1 with `worker_attendance`)
15. `otp_verifications` — `id, user_id, otp_code, expires_at, is_used, created_at`
16. `notification_logs` — `id, user_id, event_type, message, channel, status, created_at`

---

## 5. Core Functional Modules & Validation Rules
### Modules (from SRS Sections 4.1–4.16)
- **4.1 Authentication & OTP Verification**: Username/password login -> time-limited single-use OTP delivered via **real Email (SMTP)** and logged in `notification_logs` -> role-protected session.
- **4.2 User Management (Admin)**: Create, edit, activate/deactivate users; unique username & email; deactivated users cannot log in.
- **4.3 Project Management (Admin)**: Create/edit projects (`Planning`, `Ongoing`, `Completed`, `Cancelled`), assign/remove Site Managers, block delete if stock/usage/labor records exist.
- **4.4–4.5 Material Categories & Materials (Admin)**: CRUD categories & materials, activate/deactivate, filter by category, block delete if linked children/records exist.
- **4.6–4.9 Purchases, Stock, Usage & Audit Trail**:
  - Purchase -> updates `project_material_stock`, recalculates weighted average unit price, writes `IN` movement.
  - Usage -> checks `quantity_used <= quantity_available`, deducts stock, writes `OUT` movement; triggers low-stock alert if below `minimum_quantity`.
  - Adjustment (Admin) -> corrects physical stock count, writes `ADJUSTMENT` movement.
  - Stock Movement Audit Trail -> read-only (no edit/delete).
- **4.10 Site Activity Tracking**: Log daily activity with title, description, date, and `0–100` progress %.
- **4.11–4.14 Worker Types, Workers, Attendance & Payments**:
  - Worker Types CRUD (Admin); block delete if workers linked.
  - Site Workers CRUD (Admin/Site Manager); auto-fills `daily_rate` from worker type (overridable).
  - Attendance (Site Manager); unique per `(project, worker, date)`; blocks `INACTIVE` workers.
  - Payments (Site Manager); only allowed when `attendance_status == PRESENT`; 1:1 `attendance_id`; pre-fills `daily_rate` & `amount_owed`; supports `PENDING` -> `PAID`.
- **4.15 Reporting & Data Export**: Material usage report, labor cost summary, stock movement report, cross-project Admin summary; exportable to at least 2 formats (PDF, Excel, CSV).
- **4.16 Notifications**: OTP simulation + Admin low-stock alerts logged to `notification_logs`.

### Mandatory Validation Rules (Section 4.17)
- **Business Rules (5)**:
  1. Reject material usage exceeding `quantity_available`.
  2. Allow worker payment creation only with a `PRESENT` attendance record for the same project and date.
  3. Reject used or expired OTP codes.
  4. Prevent Site Managers from viewing/modifying unassigned projects.
  5. Prevent cancelling/deleting projects with active stock movements or pending worker payments.
- **Technical Rules (5)**:
  1. Non-empty validation on all required fields.
  2. Positive numeric validation on quantity, price, daily rate, and valid numeric types.
  3. Date format validation and `expected_end_date >= start_date`.
  4. Uniqueness check on `username` and `email`.
  5. Integer range `0–100` validation on `progress_percentage`.

---

## 6. Approved Value-Add & Production-Ready Features
### Core Operational Enhancements (All Approved)
1. **Mobile Responsiveness**: Responsive Bootstrap 5 layout with mobile-friendly card fallbacks for dense tables and touch-friendly site forms.
2. **Bulk Daily Attendance & Batch Payment Settlement Sheet**: Mark all active workers present/absent for a project date on one screen and settle pending daily payments in batch.
3. **Project Financial Overview & Budget vs. Actual Spend Tracker**: Optional `budget` field on `projects` with live Material Cost + Labor Cost utilization bars and overrun alerts.
4. **Interactive Project Progress Dashboard & Charts**: Chart.js visualizations for project spending breakdown, material consumption trends, and site progress.
5. **In-App Notification Center & Email Alerts**: Navbar bell badge backed by `notification_logs` plus low-stock and task-deadline email alerts to Admin/assigned managers.
6. **Low-Stock Threshold Editor & "Needs Reorder" Quick View**: Per-project stock `minimum_quantity` editing and highlighted reorder list.
7. **Automatic Demo Data Seeder**: Idempotent startup seeding with realistic sample users, projects, suppliers, materials, workers, attendance, and movements.

### Extended Construction Management Modules (User-Requested)
8. **Daily Site Reports with Photo Evidence**: Structured daily report per project capturing work completed, workers present count, materials consumed, challenges encountered, next-day plan, and construction progress photo uploads.
9. **Task Assignment & Deadlines**: Project scope tasks with start date, due date, assignee, status, completion percentage (`0–100`), overdue task indicators, and approaching-deadline notifications.
10. **Material Wastage Tracking**: Log wasted material, quantity, reason, date, reporter, and supporting evidence file; automatically deducts project stock and records an audit movement.
11. **Supplier Directory**: Manage suppliers (name, contact info, location, materials supplied) linked to `material_purchases` for full purchase history visibility.
12. **Material Transfers Between Projects**: Transfer stock from one project to another with atomic source deduction, destination addition, weighted average unit price recalculation, and linked `TRANSFER_OUT` / `TRANSFER_IN` audit movements.
13. **Multi-Project Comparison (Admin)**: Side-by-side Admin comparison of multiple projects across budget, material spend, labor cost, wastage, task completion, and overall progress.
14. **Extended Audit Logs**: System-wide read-only `audit_logs` table capturing create/update/soft-delete/auth/transfer/permission actions across entities (in addition to `material_stock_movements`).

### Production-Ready Capabilities (User-Requested)
15. **Advanced Analytics & Project Forecasting**: Burn-rate trends, projected cost-at-completion, and stock depletion estimates based on historical usage rates.
16. **Automated Scheduled Reports**: Background `IHostedService` generating periodic project summary reports (daily/weekly) and recording/emailing snapshots.
17. **Granular Permissions**: Fine-grained permission matrix/claims (e.g., `CanApprovePayments`, `CanAdjustStock`, `CanTransferMaterials`, `CanExportReports`, `CanManageSuppliers`) configurable per role/user.
18. **Offline Data Entry & Synchronization**: Service Worker + IndexedDB offline queue for key Site Manager field forms (attendance, material usage, daily site report drafts) that sync automatically when connectivity returns.

---

## 7. Decisions
*(Recorded during `/grill-me`)*
- Tech stack uses **ASP.NET Core MVC (`.NET 10.0`), C#, Razor Views, and a relational DB** per the Student Guide, overriding the original SRS stack (PostgreSQL / standalone REST API / ActiveMQ-RabbitMQ).
- **Database & ORM:** Use **MySQL / MariaDB** with **Entity Framework Core (Pomelo)** — matches existing port `3306` MySQL setup and satisfies Student Guide EF Core + parameterized query requirements.
- **Project & Git Layout:** ASP.NET Core MVC project in `final exam/SiteTrack/` (with optional xUnit test project `final exam/SiteTrack.Tests/`) and Git repository initialized at `final exam/` for clean `versioning-workflow` branching, `VERSION`, `docs/`, and submission isolation.
- **Auth & Notifications:** *(Updated by user)* Use Cookie Authentication with **real Email OTP delivery** via SMTP (replacing on-screen OTP simulation) + `INotificationService` writing to `notification_logs`.
- **Delete Behavior (CRUD):** Implement **soft delete** (`is_deleted` / `deleted_at` via EF Core global query filters) across entities so deleted records are **completely hidden in the UI**, while keeping `material_stock_movements` read-only and enforcing SRS integrity guards.
- **Email OTP Delivery:** Use **Gmail SMTP (`smtp.gmail.com:587`)** via `MailKit` with App Password loaded from environment variables / git-ignored `appsettings.Development.json` (never committed to Git).
- **Report Exports:** Support **all three formats — PDF (`QuestPDF`), Excel (`ClosedXML`), and CSV** — exceeding the SRS minimum of two.
- **Tooling & Environment:** Use **Docker** for the `.NET 10.0` SDK/runtime (`docker-compose.yml` `app` service with `host.docker.internal`), connecting to the laptop's **local XAMPP MySQL / MariaDB** on port `3306` so the database is directly inspectable in phpMyAdmin during the lecture demo.
- **EF Core & Assets:** Use **Pomelo.EntityFrameworkCore.MySql** (latest stable 9.x/10.x compatible with `net10.0`), vendor **Bootstrap 5, Chart.js, Icons, and QuestPDF fonts** locally in `wwwroot/`, and run scheduled reports via in-process **`BackgroundService`**.
- **UI Governance:** Strictly follow [docs/design-patterns.md](file:///d:/Projects/AUCA/Class/Dotnet/final%20exam/docs/design-patterns.md) and `.agent/skills/sitetrack-ui-design/SKILL.md` derived from the user's reference mockup.
- **Expanded Scope Approved:** Include all 6 suggested enhancements plus Daily Site Reports (with photos), Task Assignment & Deadlines, Material Wastage Tracking (with evidence), Supplier Directory, Material Transfers Between Projects, Multi-Project Comparison, Extended Audit Logs, Granular Permissions, Automated Scheduled Reports, Advanced Analytics/Forecasting, and Offline Data Entry & Sync.

---

## 8. Open Questions
- What is the student's `Group` name for the Student Guide cover sheet and final 3–5 page report? *(Default: `[Group TBD]` placeholder until provided)*
- Confirm replacing the mockup's bottom-right assistant box with a rule-based **Smart Site Insights & Reminders** card.

---

## 9. Out of Scope
*(From SRS Section 2.3, updated per user decisions)*
- Financial accounting, invoicing, billing, or formal payroll tax/deductions
- Full purchase-order approval / automated vendor bidding workflows (Supplier Directory & purchase history ARE in scope)
- BIM / Gantt third-party integrations
- Native mobile apps or GPS/geolocation tracking (mobile-responsive web app + PWA offline sync ARE in scope)
- Multi-tenancy across multiple companies
- Equipment/machinery maintenance scheduling
- Full legal contract/blueprint DMS (Daily Site Report progress photos & Wastage supporting evidence uploads ARE in scope)
- Client/public portal access
- Live SMS gateway or mobile money disbursement (Email OTP is real via SMTP; SMS remains out of scope)
