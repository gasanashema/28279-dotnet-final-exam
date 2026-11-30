# Phase-by-Phase Plan: SiteTrack Construction Manager (24 Phases)

Source: [plan.md](../plan.md)  
UI Spec: [design-patterns.md](./design-patterns.md) (`sitetrack-ui-design` skill)  
Exam Rubric: [student-guide.md](./student-guide.md)

---

## Progress
- [x] Phase 1: Git Repo, Solution & Docker/XAMPP Foundation (`v0.2.0`)
- [x] Phase 2: Domain Models, EF Core DbContext, XAMPP Migration & Seed Data (`v0.3.0`)
- [x] Phase 3: Base UI Shell (`_Layout`), Design Tokens & Public `Home/Index` (`v0.4.0`)
- [x] Phase 4: Real Gmail SMTP Service & Notification Logging (`v0.5.0`)
- [x] Phase 5: Cookie Authentication & Real Email OTP Login Flow (`v0.6.0`)
- [x] Phase 6: User Management CRUD & System Audit Log Baseline (`v0.7.0`)
- [x] Phase 7: Granular Permissions Matrix & Authorization Policies (`v0.8.0`)
- [x] Phase 8: Projects CRUD, Budget Field & Site Manager Assignments (`v0.9.0`)
- [x] Phase 9: Material Categories & Materials Catalog CRUD (`v0.10.0`)
- [x] Phase 10: Supplier Directory CRUD & Purchase History (`v0.11.0`)
- [x] Phase 11: Material Purchases & Weighted Average Unit Price Engine (`v0.12.0`)
- [x] Phase 12: Real-Time Project Stock, Low-Stock Alerts & Adjustments (`v0.13.0`)
- [x] Phase 13: Daily Material Usage & Read-Only Stock Audit Trail (`v0.14.0`)
- [x] Phase 14: Inter-Project Material Transfers (`v0.15.0`)
- [x] Phase 15: Material Wastage Tracking with Supporting Evidence (`v0.16.0`)
- [x] Phase 16: Worker Types & Site Workers (*Umubyizi*) CRUD (`v0.17.0`)
- [x] Phase 17: Worker Attendance & Bulk Daily Attendance Sheet (`v0.18.0`)
- [x] Phase 18: Worker Payments (1:1 `PRESENT` Guard) & Batch Settlement (`v0.19.0`)
- [x] Phase 19: Site Activities & Daily Site Reports with Photo Evidence (`v0.20.0`)
- [x] Phase 20: Project Task Assignment, Deadlines & Overdue Alerts (`v0.21.0`)
- [ ] Phase 21: Reference Bento Dashboard, Chart.js Analytics & Forecasting (`v0.22.0`)
- [ ] Phase 22: Report Exports (PDF, Excel, CSV) & Automated Scheduled Reports (`v0.23.0`)
- [ ] Phase 23: Offline PWA Data Entry & Sync + Mobile Responsiveness Audit (`v0.24.0`)
- [ ] Phase 24: Full Verification Suite & 3–5 Page Project Report (`v1.0.0`)

---

## Phases

### Phase 1: Git Repo, Solution & Docker/XAMPP Foundation
**Target Version:** `v0.2.0` | **Branch:** `feat(foundation)/solution-and-docker-setup`  
**Goal:** Initialize Git/versioning, scaffold `SiteTrack.sln` (`SiteTrack` MVC + `SiteTrack.Tests` xUnit) inside Docker, install NuGet packages, and verify local XAMPP MySQL connectivity.  
**Tasks:**
- Initialize Git repository in `FinalExam/` with `main` branch, `.gitignore` (`bin/`, `obj/`, `appsettings.Development.json`, `wwwroot/uploads/*`), `VERSION` (`0.1.0`), `docs/CHANGELOG.md`, and `docs/IMPLEMENTATION_PLAN.md`.
- Create `SiteTrack.sln`, `SiteTrack` (`dotnet new mvc -n SiteTrack`), and `SiteTrack.Tests` (`dotnet new xunit -n SiteTrack.Tests`) via `.\dotnet.ps1` in Docker.
- Install NuGet packages: `Pomelo.EntityFrameworkCore.MySql`, `Microsoft.EntityFrameworkCore.Design`, `BCrypt.Net-Next`, `MailKit`, `QuestPDF`, `ClosedXML`.
- Configure `appsettings.json` (`ConnectionStrings:DefaultConnection` targeting `host.docker.internal:3306`, DB `site_track_construction_manager_db`) and `appsettings.Example.json` (SMTP template).
- Verify solution builds and starter app responds on port `5000` in Docker.

**Acceptance criteria:**
- `.\dotnet.ps1 build FinalExam/SiteTrack.sln` and `.\dotnet.ps1 test FinalExam/SiteTrack.sln` pass cleanly.
- Git repo is clean on `main`, merged from feature branch, and tagged `v0.2.0`.

**Changelog:**
- 2026-11-26: Completed `v0.2.0` scaffold and `v0.2.1` Docker `launchSettings.json` port fix + `FinalExam` folder rename.

---

### Phase 2: Domain Models, EF Core DbContext, XAMPP Migration & Seed Data
**Target Version:** `v0.3.0` | **Branch:** `feat(database)/entities-context-and-seed`  
**Goal:** Create all 24 domain entities with Data Annotations and soft-delete filters, apply the initial EF Core migration to local XAMPP MySQL, export `docs/schema.sql`, and seed sample records.  
**Tasks:**
- Create `ISoftDeletable` (`IsDeleted`, `DeletedAt`, `DeletedBy`) and `IAuditableTimestamps` (`CreatedAt`, `UpdatedAt`) base contracts in `SiteTrack/Models/`.
- Implement all 16 SRS entities + 8 approved extension entities in `SiteTrack/Models/` with Data Annotations (`[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[Display]`).
- Configure `SiteTrackDbContext` (relationships, unique indexes, decimal precision, global `HasQueryFilter(e => !e.IsDeleted)`).
- Run `ef migrations add InitialCreate`, `ef database update` against XAMPP MySQL (`site_track_construction_manager_db`), and export `docs/schema.sql`.
- Implement idempotent `DbInitializer` seeding Admin, Site Managers, 2 Projects, Categories, Materials, Suppliers, Workers, and initial Stock; add xUnit EF schema & soft-delete filter tests.

**Acceptance criteria:**
- All tables and seeded sample rows are visible in XAMPP phpMyAdmin under `site_track_construction_manager_db`.
- Automated xUnit tests verify soft-deleted entities are excluded by default queries.

**Changelog:**
- 2026-11-26: Completed `v0.3.0` — 25 domain models, `SiteTrackDbContext` with global soft-delete filters, `InitialCreate` applied to XAMPP MariaDB (`site_track_construction_manager_db`), `docs/schema.sql`, `DbInitializer`, and 6/6 passing xUnit tests.

---

### Phase 3: Base UI Shell (`_Layout`), Design Tokens & Public `Home/Index`
**Target Version:** `v0.4.0` | **Branch:** `feat(ui)/layout-shell-and-home`  
**Goal:** Build the `SiteTrack` layout shell strictly matching `docs/design-patterns.md` with local vendored assets and the public `Home/Index` project introduction page.  
**Tasks:**
- Vendor `Bootstrap 5`, `Bootstrap Icons`, `Chart.js`, and a `.ttf` font (for `QuestPDF` & UI) locally in `SiteTrack/wwwroot/lib/` and `wwwroot/fonts/`.
- Author `wwwroot/css/site.css` implementing all `--st-*` color, border (`1px solid #E5E9F2`), radius (`16px`/`12px`/`10px`), shadow, and tabular numeric alignment tokens.
- Build `Views/Shared/_Layout.cshtml` (fixed `240px` white left sidebar, `60px` sticky header, mobile off-canvas toggle, `TempData` alert banners, validation scripts).
- Update `HomeController` and `Views/Home/Index.cshtml` to display the project title, problem description, intended users, and Sign-In CTA when unauthenticated (redirecting to Dashboard once authenticated).

**Acceptance criteria:**
- Opening `http://localhost:5000` renders `Home/Index` with zero CDN dependencies and matches `docs/design-patterns.md`.
- Sidebar collapses cleanly into an off-canvas drawer below `992px`.

**Changelog:**
- 2026-11-26: Completed `v0.4.0` — vendored Chart.js/Bootstrap Icons/TTF fonts locally, built `site.css`/`site.js`/`_Layout.cshtml` per `docs/design-patterns.md`, and verified live `Home/Index` (`HTTP 200`, `XAMPP MySQL Connected`).

---

### Phase 4: Real Gmail SMTP Service & Notification Logging
**Target Version:** `v0.5.0` | **Branch:** `feat(notifications)/gmail-smtp-and-logs`  
**Goal:** Implement real Gmail SMTP email delivery via `MailKit` and persist/display all notification events in `notification_logs`.  
**Tasks:**
- Create `IEmailService` and `MailKitEmailService` (`smtp.gmail.com:587` STARTTLS) reading credentials from `appsettings.Development.json` / environment variables with graceful error logging.
- Create `INotificationService` writing every notification (`OTP`, `LowStock`, `TaskDeadline`, `System`) to `notification_logs`.
- Build `NotificationsController` + Razor view (`Index` list with event/status filter + `MarkAsRead` POST action) and wire the header bell unread count badge.
- Add xUnit tests mocking `IEmailService` to verify `NotificationLog` persistence and read-state updates.

**Acceptance criteria:**
- Sending a test notification logs cleanly in `notification_logs` and updates the top-bar bell count.
- Missing/invalid SMTP config returns a clear controlled error without crashing the app.

**Changelog:**
- 2026-11-26: Completed `v0.5.0` & `v0.5.1` — `MailKitEmailService` (`SmtpSendRequest`), `NotificationService`, `NotificationsController`, `NotificationBadgeViewComponent`, and 11/11 passing xUnit tests.

---

### Phase 5: Cookie Authentication & Real Email OTP Login Flow
**Target Version:** `v0.6.0` | **Branch:** `feat(auth)/cookie-and-email-otp`  
**Goal:** Implement secure username/password + real 6-digit Gmail OTP login verification with expiry, single-use enforcement, and role-based access control.  
**Tasks:**
- Configure Cookie Authentication (`/Account/Login`, `/Account/VerifyOtp`, `/Account/AccessDenied`) and temporary `OtpPending` scheme in `Program.cs`.
- Implement `IAuthService` (`BCrypt` verify, `Active` user guard, cryptographic 6-digit OTP generation in `otp_verifications` with 5-minute expiry and single-use check, real email dispatch via `INotificationService`).
- Build `AccountController` + styled Razor views (`Login`, `VerifyOtp`, `ResendOtp`, `Logout`, `AccessDenied`).
- Add xUnit tests verifying expired OTP rejection, reused OTP rejection, wrong password rejection, and inactive user login blocking.

**Acceptance criteria:**
- Protected controllers redirect unverified users to Login/VerifyOtp; only valid, unexpired, unused OTP codes grant full session access.
- Real Gmail OTP arrives in inbox when valid SMTP credentials are present, and event is logged in `notification_logs`.

**Changelog:**
- 2026-11-27: User requested a normal website landing page with a Sign In button instead of a dashboard sidebar shell; added `_PublicLayout.cshtml` and redesigned `Home/Index` + auth pages (`v0.6.1`).
- 2026-11-27: Switched to a modern gradient-free industrial construction palette (structural charcoal `#1C2430`, safety amber `#D97706`, concrete stone `#F6F5F2`) across `design-patterns.md`, `sitetrack-ui-design`, `site.css`, and all Razor views (`v0.6.4`).
- 2026-11-27: Added live role-scoped Construction Command Center `/Dashboard` (`DashboardController` + Chart.js analytics + KPI strip + watchlist + action alerts) and routed post-OTP login directly to `/Dashboard` (`v0.6.6`).
- 2026-11-27: Phase 5 marked complete (`v0.6.0`–`v0.6.6`) on user approval.

---

### Phase 6: User Management CRUD & System Audit Log Baseline
**Target Version:** `v0.7.0` | **Branch:** `feat(users)/user-crud-and-audit-logs`  
**Goal:** Enable Administrators to manage user accounts (including soft delete hidden from UI) and review system-wide audit logs.  
**Tasks:**
- Build `IAuditService` recording actor, action, entity name, entity ID, and summary into immutable `audit_logs`.
- Build `AuditLogsController` + `Views/AuditLogs/Index.cshtml` (Admin-only read-only table filterable by user, entity, and date).
- Build `UsersController` + Views (`Index`, `Details`, `Create`, `Edit`, `Delete` confirmation) with duplicate `Username`/`Email` validation, `Activate`/`Deactivate` toggle, and soft delete hidden in UI.
- Add xUnit tests for duplicate username/email rejection, soft-delete hiding, and Admin-only authorization.

**Acceptance criteria:**
- Admin can create, edit, activate/deactivate, and soft-delete users; soft-deleted users vanish from all UI lists and cannot log in.
- Site Managers receive `AccessDenied` when accessing `/Users` or `/AuditLogs`.

**Changelog:**
- 2026-11-27: Completed `v0.7.0` — `IAuditService`, `AuditLogsController`, `UsersController` CRUD with duplicate/self-lock guards, `SiteTrackDbContext.SoftDelete`, and 23/23 passing tests.

---

### Phase 7: Granular Permissions Matrix & Authorization Policies
**Target Version:** `v0.8.0` | **Branch:** `feat(security)/granular-permissions`  
**Goal:** Add fine-grained permission claims and an Admin permissions matrix UI on top of `Admin` and `SiteManager` roles.  
**Tasks:**
- Define `PermissionCatalog` (`CanApprovePayments`, `CanAdjustStock`, `CanTransferMaterials`, `CanExportReports`, `CanManageSuppliers`, `CanManageTasks`, `CanLogWastage`, etc.) and seed default role grants.
- Implement `PermissionAuthorizationHandler`, `RequirePermissionAttribute`, and include granted permission claims during OTP sign-in.
- Build `PermissionsController` + `Views/Permissions/Manage.cshtml` allowing Admin to toggle per-user permissions and log changes to `audit_logs`.
- Add xUnit tests verifying granted vs. revoked permission policy outcomes.

**Acceptance criteria:**
- Revoking a permission from a user blocks access to the guarded action cleanly via `AccessDenied` and updates `audit_logs`.

**Changelog:**
- 2026-11-27: Completed `v0.8.0` — `PermissionCatalog`, `PermissionAuthorizationHandler` & `PermissionPolicyProvider` (`[RequirePermission]`), `IPermissionService`, `/Permissions` matrix UI, role-default seeding, OTP claim integration, and 27/27 passing tests.

---

### Phase 8: Projects CRUD, Budget Field & Site Manager Assignments
**Target Version:** `v0.9.0` | **Branch:** `feat(projects)/projects-and-manager-scoping`  
**Goal:** Deliver Project management (with optional `Budget`), Site Manager assignment, and strict project-scoping enforcement across roles.  
**Tasks:**
- Build `IProjectScopeService` (`GetAccessibleProjectIdsAsync`, `HasProjectAccessAsync`) restricting `SiteManager` strictly to active `project_managers` assignments.
- Build `ProjectsController` + Views (`Index`, `Details`, `Create`, `Edit`, `Delete` confirmation) enforcing `ExpectedEndDate >= StartDate`, status transitions (`Planning`, `Ongoing`, `Completed`, `Cancelled`), and blocking cancel/delete if active stock movements or pending payments exist.
- Add Assign/Remove Site Manager actions inside `Projects/Details` (or dedicated assignment modal/view).
- Add xUnit tests for date-range validation, delete/cancel guards, and Site Manager isolation.

**Acceptance criteria:**
- Admin manages all projects and Site Manager assignments; Site Managers only see and access projects assigned to them.
- Attempting to delete/cancel a project with active stock movements or pending payments displays a clear validation error.

**Changelog:**
- 2026-11-27: Completed `v0.9.0` — `IProjectScopeService`, `ProjectsController`, `[RequirePermission(CanManageProjects)]`, Assign/Remove Site Managers, schedule/dependency guards, Projects views, and 31/31 passing tests.

---

### Phase 9: Material Categories & Materials Catalog CRUD
**Target Version:** `v0.10.0` | **Branch:** `feat(catalog)/material-categories-and-materials`  
**Goal:** Deliver Admin CRUD for Material Categories and Construction Materials with category filtering and referential integrity delete guards.  
**Tasks:**
- Build `MaterialCategoriesController` + Views (`Index`, `Create`, `Edit`, `Delete`) blocking deletion when active materials are linked.
- Build `MaterialsController` + Views (`Index` filterable by category/status, `Details`, `Create`, `Edit`, `Delete`, `ToggleStatus`) blocking deletion when active purchases or usage records exist.
- Add xUnit tests for category/material delete guards, positive `CurrentPrice` validation, and soft delete visibility.

**Acceptance criteria:**
- Admin can create, edit, activate/deactivate, filter, and soft-delete unreferenced categories and materials.
- Linked categories/materials show a friendly error message when deletion is attempted.

**Changelog:**
- 2026-11-27: Completed `v0.10.0` — `MaterialCategoriesController`, `MaterialsController`, `[RequirePermission(CanManageCatalog)]`, positive price & delete integrity guards, Catalog views, and 37/37 passing tests.

---

### Phase 10: Supplier Directory CRUD & Purchase History
**Target Version:** `v0.11.0` | **Branch:** `feat(suppliers)/supplier-directory`  
**Goal:** Implement the Supplier Directory storing vendor contacts, locations, supplied materials, and linked purchase history.  
**Tasks:**
- Build `SuppliersController` + Views (`Index`, `Details` showing purchase history summary, `Create`, `Edit`, `Delete`, `ToggleStatus`) protected by `CanManageSuppliers`.
- Add search and status filters matching `design-patterns.md` table standards.
- Add xUnit tests for supplier CRUD, validation, and soft delete.

**Acceptance criteria:**
- Authorized users can manage suppliers and inspect supplier details cleanly in desktop and mobile views.

**Changelog:**
- 2026-11-27: Completed `v0.11.0` — `SuppliersController`, `[RequirePermission(CanManageSuppliers)]`, supplier purchase history summary, search/status filters, views, and 40/40 passing tests.

---

### Phase 11: Material Purchases & Weighted Average Unit Price Engine
**Target Version:** `v0.12.0` | **Branch:** `feat(inventory)/material-purchases`  
**Goal:** Record material purchases per project (linked to optional Supplier), automatically update project stock, recalculate weighted average unit price, and write `IN` stock movements.  
**Tasks:**
- Build `IInventoryService.RecordPurchaseAsync` (atomic DB transaction: insert `MaterialPurchase`, upsert `ProjectMaterialStock`, compute weighted average unit price, insert `IN` `MaterialStockMovement`).
- Build `IInventoryService` safe Edit/Soft-Delete purchase reversal (only permitted if `ProjectMaterialStock.QuantityAvailable` remains `>= 0`).
- Build `MaterialPurchasesController` + Views (`Index` filterable by project & date range, `Details`, `Create`, `Edit`, `Delete`).
- Add xUnit tests verifying weighted average calculation across multiple purchases at different unit prices.

**Acceptance criteria:**
- Recording a purchase updates `project_material_stock.quantity_available` and `average_unit_price` and creates a matching `IN` movement in `material_stock_movements`.

**Changelog:**
- 2026-11-27: Completed `v0.12.0` — `IInventoryService` (`RecordPurchaseAsync`, weighted average pricing, safe Edit/Delete reversal guards), `MaterialPurchasesController`, `[RequirePermission(CanRecordPurchases)]`, views, and 43/43 passing tests.

---

### Phase 12: Real-Time Project Stock, Low-Stock Alerts & Adjustments
**Target Version:** `v0.13.0` | **Branch:** `feat(inventory)/project-stock-and-adjustments`  
**Goal:** Display per-project real-time stock levels with low-stock highlighting, minimum threshold editing, "Needs Reorder" filtering, and Admin stock adjustments.  
**Tasks:**
- Build `ProjectStockController` + Views (`Index` with project filter, "Needs Reorder" toggle, and low-stock row highlighting).
- Add `EditThreshold` action (`MinimumQuantity >= 0`) and Admin-only `AdjustStock` action (`CanAdjustStock`) writing an `ADJUSTMENT` record to `material_stock_movements`.
- Trigger Admin low-stock notification + email via `INotificationService` whenever `QuantityAvailable < MinimumQuantity`.
- Add xUnit tests for stock adjustment bounds (`QuantityAvailable >= 0`) and low-stock alert triggering.

**Acceptance criteria:**
- Stock items below `MinimumQuantity` are visually highlighted in amber/red and generate an Admin notification in `notification_logs`.
- Admin stock adjustments update stock atomically and append an `ADJUSTMENT` audit row.

**Changelog:**
- 2026-11-27: Completed `v0.13.0` — `UpdateMinimumThresholdAsync`, atomic `AdjustStockAsync`, Admin `LowStock` System + Email notifications, `ProjectStockController`, `[RequirePermission(CanAdjustStock)]`, views, and 46/46 passing tests.

---

### Phase 13: Daily Material Usage & Read-Only Stock Audit Trail
**Target Version:** `v0.14.0` | **Branch:** `feat(inventory)/material-usage-and-audit-trail`  
**Goal:** Enable Site Managers to record daily material usage against available stock and provide a strictly read-only stock movement audit trail.  
**Tasks:**
- Implement `IInventoryService.RecordUsageAsync` (enforcing `QuantityUsed > 0` and `QuantityUsed <= QuantityAvailable`, deducting stock at `AverageUnitPrice`, appending `OUT` movement, checking low-stock alert) + safe reversal on Edit/Soft-Delete.
- Build `MaterialUsageController` + Views (`Index` filterable by project & date range, `Details`, `Create`, `Edit`, `Delete`).
- Build `StockMovementsController` + `Views/StockMovements/Index.cshtml` (strictly read-only history per project, material, movement type, and date range—zero Edit/Delete routes).
- Add xUnit tests confirming over-stock usage rejection and `StockMovements` immutability.

**Acceptance criteria:**
- Submitting material usage exceeding `QuantityAvailable` is rejected with a clear validation error.
- Every purchase, usage, and adjustment appears chronologically in `StockMovements` with no edit or delete actions.

**Changelog:**
- 2026-11-27: Completed `v0.14.0` — `RecordUsageAsync` / `UpdateUsageAsync` / `DeleteUsageAsync`, `MaterialUsageController`, strictly read-only `StockMovementsController`, views, and 50/50 passing tests.

---

### Phase 14: Inter-Project Material Transfers
**Target Version:** `v0.15.0` | **Branch:** `feat(inventory)/inter-project-transfers`  
**Goal:** Allow authorized users to transfer materials atomically from one project's stock to another with paired audit movements.  
**Tasks:**
- Implement `IInventoryService.TransferMaterialAsync` verifying `SourceProjectId != DestinationProjectId` and `Quantity <= SourceStock.QuantityAvailable`, deducting source stock, updating destination stock + weighted average unit price, and writing paired `TRANSFER_OUT` / `TRANSFER_IN` movements.
- Build `MaterialTransfersController` + Views (`Index`, `Details`, `Create`) guarded by `CanTransferMaterials` and project scope.
- Add xUnit tests for transfer atomicity, same-project rejection, and insufficient source stock rejection.

**Acceptance criteria:**
- Completing a transfer decreases source stock, increases destination stock, and writes both `TRANSFER_OUT` and `TRANSFER_IN` audit movements.

**Changelog:**
- 2026-11-27: Completed `v0.15.0` — atomic `TransferMaterialAsync` with paired `TRANSFER_OUT` / `TRANSFER_IN` audit rows, `MaterialTransfersController`, `[RequirePermission(CanTransferMaterials)]`, views, and 53/53 passing tests.

---

### Phase 15: Material Wastage Tracking with Supporting Evidence
**Target Version:** `v0.16.0` | **Branch:** `feat(inventory)/material-wastage`  
**Goal:** Track on-site material wastage with reason, quantity, and supporting photo/file evidence while deducting stock cleanly.  
**Tasks:**
- Build safe file upload helper validating image/PDF extensions and max file size, saving evidence under `wwwroot/uploads/wastage/`.
- Implement `IInventoryService.RecordWastageAsync` enforcing `QuantityWasted <= QuantityAvailable`, deducting stock, writing `WASTAGE` audit movement, and checking low-stock threshold.
- Build `MaterialWastageController` + Views (`Index`, `Details`, `Create`, `Delete` with safe reversal) guarded by `CanLogWastage`.
- Add xUnit tests for over-stock wastage rejection and evidence path validation.

**Acceptance criteria:**
- Wastage records deduct project stock, display uploaded evidence on the Details view, and log a `WASTAGE` stock movement.

**Changelog:**
- 2026-11-27: Completed `v0.16.0` — `IFileUploadService` (`wwwroot/uploads/wastage/`), `RecordWastageAsync` / `DeleteWastageAsync`, `MaterialWastageController`, `[RequirePermission(CanLogWastage)]`, image/PDF preview views, and 56/56 passing tests.

---

### Phase 16: Worker Types & Site Workers (*Umubyizi*) CRUD
**Target Version:** `v0.17.0` | **Branch:** `feat(labor)/worker-types-and-workers`  
**Goal:** Implement Admin CRUD for Worker Types and Admin/Site Manager CRUD for daily workers (*umubyizi*) with auto-prefilled overridable daily rates.  
**Tasks:**
- Build `WorkerTypesController` + Views (`Index`, `Create`, `Edit`, `Delete` blocking deletion if active workers are linked).
- Build `SiteWorkersController` + Views (`Index` filterable by worker type & status, `Details`, `Create`, `Edit`, `Delete`, `ToggleStatus`) pre-filling `DailyRate` from selected `WorkerType.DefaultDailyRate` via client JS + server fallback while allowing manual override.
- Add xUnit tests for worker type delete guard, positive `DailyRate` validation, and soft delete.

**Acceptance criteria:**
- Selecting a Worker Type on worker creation auto-fills `DailyRate` and allows overriding it before saving.
- Inactive workers remain toggleable and soft-deleted workers are hidden everywhere in the UI.

**Changelog:**
- 2026-11-27: Completed `v0.17.0` — `WorkerTypesController` with linked-worker delete protection, `SiteWorkersController` with JS/server `DailyRate` prefill and override, status toggling, views, and 61/61 passing tests.

---

### Phase 17: Worker Attendance & Bulk Daily Attendance Sheet
**Target Version:** `v0.18.0` | **Branch:** `feat(labor)/worker-attendance`  
**Goal:** Enable Site Managers to record single and bulk daily attendance for active workers while enforcing per-project-per-day uniqueness.  
**Tasks:**
- Implement `ILaborService` attendance operations enforcing `SiteWorker.Status == Active` and unique `(ProjectId, WorkerId, WorkDate)`.
- Build `WorkerAttendanceController` + Views (`Index` filterable by project, worker, and date, `Create`, `Edit`, `Delete`).
- Add `BulkMark` (GET/POST) **Bulk Daily Attendance Sheet** view listing all active workers for a selected project & date so a Site Manager can mark Present/Absent/Half-Day in one submission.
- Add xUnit tests for inactive-worker rejection, duplicate attendance rejection, and bulk attendance persistence.

**Acceptance criteria:**
- Inactive workers cannot be marked for attendance; duplicate attendance for the same worker, project, and date is rejected cleanly.
- Bulk Daily Attendance Sheet records multiple worker attendance entries in a single submit.

**Changelog:**
- 2026-11-27: Completed `v0.18.0` — `ILaborService` (`RecordAttendanceAsync`, `UpdateAttendanceAsync`, `DeleteAttendanceAsync`, `BulkMarkAttendanceAsync`), `WorkerAttendanceController`, Bulk Daily Sheet, views, and 64/64 passing tests.

---

### Phase 18: Worker Payments (1:1 `PRESENT` Guard) & Batch Settlement
**Target Version:** `v0.19.0` | **Branch:** `feat(labor)/worker-payments`  
**Goal:** Implement daily wage payment recording strictly linked 1:1 to `PRESENT` attendance records, with `Pending -> Paid` single and batch settlement.  
**Tasks:**
- Implement `ILaborService` payment operations enforcing: attendance exists, `AttendanceStatus == Present`, 1:1 `AttendanceId` uniqueness, pre-filled `DailyRate` & `AmountOwed`, and `AmountPaid <= AmountOwed`.
- Build `WorkerPaymentsController` + Views (`Index` filterable by project, worker, payment status, and date range, `Details`, `Create`, `Edit`, `Delete`, `MarkPaid`).
- Add `BatchSettle` action allowing authorized users (`CanApprovePayments`) to settle multiple `Pending` payments to `Paid` in one action.
- Add xUnit tests verifying payment rejection for missing/absent attendance and duplicate attendance payment rejection.

**Acceptance criteria:**
- No payment record can be created unless a `Present` attendance record exists for that worker, project, and date, and each attendance record allows at most one payment.
- Batch settlement updates `Pending` records to `Paid` with `PaidById` and `AmountPaid`.

**Changelog:**
- 2026-11-27: Completed `v0.19.0` — `ILaborService` payment engine (`RecordPaymentAsync`, `UpdatePaymentAsync`, `MarkPaymentPaidAsync`, `BatchSettlePaymentsAsync`, `DeletePaymentAsync`), `WorkerPaymentsController`, `[RequirePermission(CanApprovePayments)]`, views, and 66/66 passing tests.

---

### Phase 19: Site Activities & Daily Site Reports with Photo Evidence
**Target Version:** `v0.20.0` | **Branch:** `feat(site-ops)/activities-and-daily-reports`  
**Goal:** Deliver daily Site Activity logs (`0–100%` progress) and structured Daily Site Reports with construction progress photo uploads.  
**Tasks:**
- Build `ProjectActivitiesController` + Views (`Index` filterable by project & date, `Details`, `Create`, `Edit`, `Delete`) enforcing `0 <= ProgressPercentage <= 100`.
- Build `DailySiteReportsController` + Views (`Index`, `Details` with photo gallery, `Create`, `Edit`, `Delete`) capturing work completed, workers present count, materials consumed summary, challenges, next-day plan, and multi-photo upload saved under `wwwroot/uploads/reports/`.
- Add xUnit tests for `0–100` integer progress validation and photo file extension/size validation.

**Acceptance criteria:**
- Progress values `< 0` or `> 100` are rejected with clear validation errors.
- Daily Site Reports upload, store, and render progress photos cleanly in the Details gallery.

**Changelog:**
- 2026-11-30: Completed `v0.20.0` — `ProjectActivitiesController`, `DailySiteReportsController`, `IFileUploadService` multi-photo gallery (`wwwroot/uploads/reports/`), views, `README.md`, and 73/73 passing tests.

---

### Phase 20: Project Task Assignment, Deadlines & Overdue Alerts
**Target Version:** `v0.21.0` | **Branch:** `feat(tasks)/task-assignment-and-deadlines`  
**Goal:** Implement Project Task assignment with start/due dates, priority, completion percentage, overdue detection, and deadline notifications.  
**Tasks:**
- Build `TasksController` + Views (`Index` with "My Tasks", project, status, priority, and overdue filters, `Details`, `Create`, `Edit`, `Delete`, `QuickComplete` toggle) enforcing `DueDate >= StartDate` and `0–100` completion %.
- Integrate approaching-deadline (`<= 48h`) and overdue task alerts into `INotificationService` (`notification_logs` + email option).
- Add xUnit tests for task date validation, overdue status calculation, and deadline notification generation.

**Acceptance criteria:**
- Overdue and approaching-deadline tasks display distinct semantic badges and generate notifications in `notification_logs`.

**Changelog:**
- `ITaskService` / `TaskService`: `GetDeadlineState()` (OnTrack / Approaching ≤ 48h / Overdue / Completed), `NotifyForTaskIfDueOrOverdueAsync()` (once-per-day deduplication), `ScanAndNotifyUpcomingAndOverdueTasksAsync()`.
- `TasksController` with CRUD, `QuickComplete` toggle, `CheckDeadlines` batch scan, `Index` with five filter axes (project, status, priority, myTasks, overdueOnly, search).
- `TaskFormViewModel` enforcing `DueDate ≥ StartDate` via `IValidatableObject` and `0–100` completion via `[Range]`.
- Flat construction UI views (`Index` KPI strip with Open/DueSoon/Overdue/Completed counts, priority pills, semantic deadline badges, progress bars).
- Sidebar **Project Tasks** link in `_Layout.cshtml`.
- `TaskServiceTests.cs` (16 test cases): ViewModel validation, all four deadline states, 48 h boundary, scan integration, controller access control.
- **Released:** `v0.21.0` on 2026-11-30.

---

### Phase 21: Reference Bento Dashboard, Chart.js Analytics & Forecasting
**Target Version:** `v0.22.0` | **Branch:** `feat(dashboard)/bento-analytics-and-forecasting`  
**Goal:** Implement the complete BuildAxis-inspired Bento Dashboard, Chart.js analytics, burn-rate forecasting, multi-project comparison, `Ctrl+K` search, and `+ Quick Create`.  
**Tasks:**
- Build `IAnalyticsService` calculating Health Score (`0–100`), Budget Utilization (Total, Material+Labor Utilized, Pending Commitments, Balance), Timeline Planned vs. Actual vs. Forecast series, material depletion days-left forecast, and `Smart Site Insights & Reminders`.
- Upgrade `DashboardController` + `Views/Dashboard/Index.cshtml` to match the full `docs/design-patterns.md` layout (Hero Banner + Health Ring, 6 KPI cards, 3 Chart.js panels, Quick Links bar, 3 operational feeds, and Right Context Rail with mini Calendar, My Tasks, Notifications, Smart Insights).
- Build `ProjectsController.Compare` (Admin side-by-side comparison), global `Ctrl+K` Search endpoint/modal, and `+ Quick Create` header menu.
- Add xUnit tests verifying budget utilization, burn-rate forecasting math, and role-scoped dashboard totals.

**Acceptance criteria:**
- Dashboard matches `docs/design-patterns.md` visual hierarchy with real MySQL metrics and role scoping (Admin cross-project vs. Site Manager assigned projects).
- Multi-Project Comparison and `Ctrl+K` global search return accurate live records.

**Changelog:**
- `ITaskService` / `TaskService`: `GetDeadlineState()` (OnTrack / Approaching ≤ 48h / Overdue / Completed), `NotifyForTaskIfDueOrOverdueAsync()` (once-per-day deduplication), `ScanAndNotifyUpcomingAndOverdueTasksAsync()`.
- `TasksController` with CRUD, `QuickComplete` toggle, `CheckDeadlines` batch scan, `Index` with five filter axes (project, status, priority, myTasks, overdueOnly, search).
- `TaskFormViewModel` enforcing `DueDate ≥ StartDate` via `IValidatableObject` and `0–100` completion via `[Range]`.
- Flat construction UI views (`Index` KPI strip with Open/DueSoon/Overdue/Completed counts, priority pills, semantic deadline badges, progress bars).
- Sidebar **Project Tasks** link in `_Layout.cshtml`.
- `TaskServiceTests.cs` (16 test cases): ViewModel validation, all four deadline states, 48 h boundary, scan integration, controller access control.
- **Released:** `v0.21.0` on 2026-11-30.

---

### Phase 22: Report Exports (PDF, Excel, CSV) & Automated Scheduled Reports
**Target Version:** `v0.23.0` | **Branch:** `feat(reports)/exports-and-scheduler`  
**Goal:** Generate filterable operational reports exportable to PDF (`QuestPDF`), Excel (`.xlsx` via `ClosedXML`), and CSV, plus automated scheduled report snapshots.  
**Tasks:**
- Implement `IReportExportService` producing formatted PDF (`QuestPDF` using vendored `.ttf` fonts), Excel (`ClosedXML`), and CSV files.
- Build `ReportsController` + Views for: Material Usage Report, Labor Cost Summary Report, Stock Movement Report, and Admin Cross-Project Summary (with date-range/project filters and PDF/Excel/CSV download actions, guarded by `CanExportReports`).
- Implement `ScheduledReportHostedService` (`BackgroundService`) generating periodic report snapshots stored in `scheduled_report_snapshots` and running periodic low-stock/deadline checks.
- Add xUnit tests verifying PDF/Excel/CSV byte output validity and date-range filtering.

**Acceptance criteria:**
- All 4 reports render cleanly in the browser and download valid, non-empty `.pdf`, `.xlsx`, and `.csv` files.
- Scheduled report snapshots appear in the Reports archive and log runs in `notification_logs`.

**Changelog:**
- `ITaskService` / `TaskService`: `GetDeadlineState()` (OnTrack / Approaching ≤ 48h / Overdue / Completed), `NotifyForTaskIfDueOrOverdueAsync()` (once-per-day deduplication), `ScanAndNotifyUpcomingAndOverdueTasksAsync()`.
- `TasksController` with CRUD, `QuickComplete` toggle, `CheckDeadlines` batch scan, `Index` with five filter axes (project, status, priority, myTasks, overdueOnly, search).
- `TaskFormViewModel` enforcing `DueDate ≥ StartDate` via `IValidatableObject` and `0–100` completion via `[Range]`.
- Flat construction UI views (`Index` KPI strip with Open/DueSoon/Overdue/Completed counts, priority pills, semantic deadline badges, progress bars).
- Sidebar **Project Tasks** link in `_Layout.cshtml`.
- `TaskServiceTests.cs` (16 test cases): ViewModel validation, all four deadline states, 48 h boundary, scan integration, controller access control.
- **Released:** `v0.21.0` on 2026-11-30.

---

### Phase 23: Offline PWA Data Entry & Sync + Mobile Responsiveness Audit
**Target Version:** `v0.24.0` | **Branch:** `feat(pwa)/offline-sync-and-mobile`  
**Goal:** Add Service Worker + IndexedDB offline queuing for Attendance, Material Usage, and Daily Site Report drafts with anti-forgery-safe server sync, and verify mobile responsiveness across all views.  
**Tasks:**
- Add `wwwroot/manifest.webmanifest` and `wwwroot/sw.js` caching app shell and local `wwwroot/lib/` assets.
- Implement `wwwroot/js/offline-sync.js` (IndexedDB queue, top-bar offline/pending-sync indicator, auto-sync on `online` event) integrated into Attendance, Material Usage, and Daily Site Report forms.
- Build `SyncController` (`[Authorize]`, `[ValidateAntiForgeryToken]`) validating project scope, available stock, and attendance uniqueness before persisting queued items.
- Perform full mobile (`390x844`) and tablet (`768x1024`) layout audit across all Razor views per `sitetrack-ui-design`.
- Add xUnit tests for `SyncController` conflict/validation handling.

**Acceptance criteria:**
- Queuing Attendance, Usage, or Report drafts while offline in DevTools stores them in IndexedDB and syncs them cleanly to MySQL on reconnect.
- All primary pages render cleanly at `390px` width with zero horizontal overflow.

**Changelog:**
- `ITaskService` / `TaskService`: `GetDeadlineState()` (OnTrack / Approaching ≤ 48h / Overdue / Completed), `NotifyForTaskIfDueOrOverdueAsync()` (once-per-day deduplication), `ScanAndNotifyUpcomingAndOverdueTasksAsync()`.
- `TasksController` with CRUD, `QuickComplete` toggle, `CheckDeadlines` batch scan, `Index` with five filter axes (project, status, priority, myTasks, overdueOnly, search).
- `TaskFormViewModel` enforcing `DueDate ≥ StartDate` via `IValidatableObject` and `0–100` completion via `[Range]`.
- Flat construction UI views (`Index` KPI strip with Open/DueSoon/Overdue/Completed counts, priority pills, semantic deadline badges, progress bars).
- Sidebar **Project Tasks** link in `_Layout.cshtml`.
- `TaskServiceTests.cs` (16 test cases): ViewModel validation, all four deadline states, 48 h boundary, scan integration, controller access control.
- **Released:** `v0.21.0` on 2026-11-30.

---

### Phase 24: Full Verification Suite & 3–5 Page Project Report
**Target Version:** `v1.0.0` | **Branch:** `feat(release)/verification-and-report`  
**Goal:** Execute complete automated and live XAMPP MySQL verification across all Student Guide and SRS rules and produce the 3–5 page final academic project report.  
**Tasks:**
- Expand `SiteTrack.Tests` to cover every Business Validation Rule (5/5), Technical Validation Rule (5/5), and controller CRUD flow; run `dotnet test` inside Docker.
- Execute full live verification checklist against XAMPP MySQL (`site_track_construction_manager_db`), Gmail SMTP OTP, soft-delete UI invisibility, CRUD forms, exports, and offline/mobile flows.
- Write the concise 3–5 page project report (`docs/project-report.md` and PDF copy) covering Student Info cover sheet, problem & objectives, database design (ERD/tables), MVC architecture, features, and testing evidence.
- Finalize `VERSION` (`1.0.0`), `docs/CHANGELOG.md`, `docs/IMPLEMENTATION_PLAN.md`, merge to `main`, and tag `v1.0.0`.

**Acceptance criteria:**
- 100% of automated tests pass in Docker (`.\dotnet.ps1 test FinalExam/SiteTrack.sln`).
- All 40-mark Student Guide rubric items and SRS functional requirements are verified end-to-end with XAMPP MySQL.
- `docs/project-report.md` / PDF is complete and concise (3–5 pages).

**Changelog:**
- `ITaskService` / `TaskService`: `GetDeadlineState()` (OnTrack / Approaching ≤ 48h / Overdue / Completed), `NotifyForTaskIfDueOrOverdueAsync()` (once-per-day deduplication), `ScanAndNotifyUpcomingAndOverdueTasksAsync()`.
- `TasksController` with CRUD, `QuickComplete` toggle, `CheckDeadlines` batch scan, `Index` with five filter axes (project, status, priority, myTasks, overdueOnly, search).
- `TaskFormViewModel` enforcing `DueDate ≥ StartDate` via `IValidatableObject` and `0–100` completion via `[Range]`.
- Flat construction UI views (`Index` KPI strip with Open/DueSoon/Overdue/Completed counts, priority pills, semantic deadline badges, progress bars).
- Sidebar **Project Tasks** link in `_Layout.cshtml`.
- `TaskServiceTests.cs` (16 test cases): ViewModel validation, all four deadline states, 48 h boundary, scan integration, controller access control.
- **Released:** `v0.21.0` on 2026-11-30.
