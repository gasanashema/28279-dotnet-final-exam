# Changelog

All notable changes to **SiteTrack Construction Manager** will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.21.0] - 2026-11-30
### Added
- `Services/TaskService.cs` (`ITaskService`, `TaskService`) with `GetDeadlineState()` returning `OnTrack / Approaching (≤ 48 h) / Overdue / Completed`, `NotifyForTaskIfDueOrOverdueAsync()` with once-per-day deduplication via `INotificationService` (system + email alerts), and `ScanAndNotifyUpcomingAndOverdueTasksAsync()` for batch deadline scanning.
- `Controllers/TasksController.cs` with full CRUD (`Index`, `Details`, `Create`, `Edit`, `Delete`), `QuickComplete` toggle (Completed ↔ InProgress), `CheckDeadlines` batch scan; `Index` filterable by project, status, priority, "My Tasks", overdue-only, and free-text search; write actions gated by `[RequirePermission(PermissionCatalog.CanManageTasks)]`.
- `ViewModels/TaskViewModels.cs` — `TaskFormViewModel` (IValidatableObject: DueDate ≥ StartDate, CompletionPercentage 0–100), `ProjectTaskListItemViewModel`, `TasksIndexViewModel` (KPI counts: Open, DueSoon, Overdue, Completed), `TaskDetailsViewModel`.
- Flat construction UI views in `Views/Tasks/` (`Index` with KPI strip, priority pills, overdue/due-soon badges, progress bars; `Details`; `Create`; `Edit`; `Delete`).
- Sidebar **Project Tasks** link in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/TaskServiceTests.cs` covering `CompletionPercentage` bounds, `DueDate ≥ StartDate` IValidatableObject checks, all four `GetDeadlineState` outcomes (OnTrack, Approaching, Overdue, Completed), 48 h boundary case, `ScanAndNotifyUpcomingAndOverdueTasksAsync`, and controller permission enforcement.

## [0.20.0] - 2026-11-30
### Added
- `Controllers/ProjectActivitiesController.cs` and `Views/ProjectActivities/` (`Index`, `Details`, `Create`, `Edit`, `Delete`), project-scoped via `IProjectScopeService`, tracking field progress (`0–100%`) with semantic progress bars and audit logging.
- `Controllers/DailySiteReportsController.cs`, `ViewModels/SiteOpsViewModels.cs`, and `Views/DailySiteReports/` (`Index`, `Details` with photo evidence gallery + photo removal, `Create`, `Edit`, `Delete`) reusing `IFileUploadService` (`wwwroot/uploads/reports/`, image-only `.jpg/.jpeg/.png/.webp` up to 5 MB).
- Sidebar navigation links (**Site Activities**, **Daily Site Reports**) in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/SiteOperationsTests.cs` validating `0–100%` integer progress bounds, image-only photo upload extension/size enforcement, multi-photo persistence, and Site Manager project isolation.

## [0.19.0] - 2026-11-27
### Added
- Extended `ILaborService` / `LaborService` with daily wage payment operations (`RecordPaymentAsync`, `UpdatePaymentAsync`, `MarkPaymentPaidAsync`, `BatchSettlePaymentsAsync`, `DeletePaymentAsync`) enforcing strict 1:1 `Present` attendance validation, `AmountPaid <= AmountOwed`, pre-filled `DailyRate` / `AmountOwed`, and `Pending -> Paid` settlement tracking `PaidById`.
- `Controllers/WorkerPaymentsController.cs`, `ViewModels/PaymentViewModels.cs`, and flat construction UI views in `Views/WorkerPayments/` (`Index` with Pending/Paid batch settlement checkboxes & KPI totals, `Details`, `Create` auto-prefilling from eligible `Present` attendances, `Edit`, `Delete`), gated by `[RequirePermission(PermissionCatalog.CanApprovePayments)]` and project-scoped via `IProjectScopeService`.
- Sidebar **Worker Payments** link in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/WorkerPaymentsTests.cs` verifying rejection of missing/absent attendance payments, duplicate 1:1 payments, over-payment bounds, and `BatchSettle` persistence.

## [0.18.0] - 2026-11-27
### Added
- `Services/LaborService.cs` (`ILaborService`, `LaborService`) enforcing `SiteWorker.Status == Active`, `(ProjectId, WorkerId, WorkDate)` uniqueness, linked-payment protection on delete/edit, and transactional `BulkMarkAttendanceAsync`.
- `Controllers/WorkerAttendanceController.cs`, `ViewModels/AttendanceViewModels.cs`, and flat construction UI views in `Views/WorkerAttendance/` (`Index` filterable by project, worker, date, and status; `Create`; `Edit`; `Delete`; and `BulkMark` Daily Attendance Sheet), scoped to assigned sites via `IProjectScopeService`.
- Sidebar links (**Worker Attendance**, **Bulk Attendance Sheet**) in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/WorkerAttendanceTests.cs` covering inactive-worker rejection, duplicate per-project-per-day rejection, bulk sheet persistence, and Site Manager project isolation.

## [0.17.0] - 2026-11-27
### Added
- `Controllers/WorkerTypesController.cs` and `Views/WorkerTypes/` (`Index`, `Create`, `Edit`, `Delete`), gated by `[RequirePermission(PermissionCatalog.CanManageCatalog)]`, preventing deletion while active site workers remain assigned.
- `Controllers/SiteWorkersController.cs`, `ViewModels/LaborWorkerViewModels.cs`, and `Views/SiteWorkers/` (`Index` filterable by Worker Type/Status/Search, `Details`, `Create`, `Edit`, `Delete`, `ToggleStatus`) accessible to Admins and Site Managers, auto-prefilling `DailyRate` from `WorkerType.DefaultDailyRate` via client script and server fallback while supporting manual overrides.
- Sidebar **Labor & Workforce** section (**Worker Types**, **Site Workers**) in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/LaborWorkersTests.cs` verifying worker type delete protection, positive `DailyRate` validation, automatic rate prefill/override, status toggling, and soft-delete hiding.

## [0.16.0] - 2026-11-27
### Added
- `Services/FileUploadService.cs` (`IFileUploadService`, `FileUploadService`) validating upload extensions (`.jpg`, `.jpeg`, `.png`, `.webp`, `.pdf`) and 5 MB max file size, saving evidence securely under `wwwroot/uploads/wastage/`.
- Extended `IInventoryService` / `InventoryService` with `RecordWastageAsync` and `DeleteWastageAsync` enforcing `QuantityWasted <= QuantityAvailable`, deducting stock at weighted average cost, writing `WASTAGE` / reversal `ADJUSTMENT` movements, and running low-stock notifications.
- `Controllers/MaterialWastageController.cs`, `ViewModels/WastageViewModels.cs`, and flat construction UI views in `Views/MaterialWastage/` (`Index`, `Details` with image/PDF evidence display, `Create` with multipart upload, `Delete` reversal confirmation), gated by `[RequirePermission(PermissionCatalog.CanLogWastage)]` and project-scoped via `IProjectScopeService`.
- Sidebar **Material Wastage** link in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/MaterialWastageTests.cs` validating file upload constraints, over-stock wastage rejection, `WASTAGE` stock deduction and reversal, and Site Manager scoping.

## [0.15.0] - 2026-11-27
### Added
- Extended `IInventoryService` / `InventoryService` with atomic `TransferMaterialAsync`: rejects `SourceProjectId == DestinationProjectId` and insufficient source stock, deducts source `ProjectMaterialStock`, upserts destination stock with weighted average unit price recalculation, emits paired `TRANSFER_OUT` and `TRANSFER_IN` movements in `material_stock_movements`, records `AuditLogs`, and triggers source low-stock notifications.
- `Controllers/MaterialTransfersController.cs`, `ViewModels/TransferViewModels.cs`, and flat construction UI views in `Views/MaterialTransfers/` (`Index`, `Details`, `Create`), gated by `[RequirePermission(PermissionCatalog.CanTransferMaterials)]` and project scope via `IProjectScopeService`.
- Sidebar **Material Transfers** link in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/MaterialTransferTests.cs` verifying atomic paired transfers, weighted-average recalculation on destination stock, same-project/over-stock rejection, and Site Manager source-project scoping.

## [0.14.0] - 2026-11-27
### Added
- Extended `IInventoryService` / `InventoryService` with `RecordUsageAsync`, `UpdateUsageAsync`, and `DeleteUsageAsync` enforcing `QuantityUsed > 0` and `QuantityUsed <= QuantityAvailable`, deducting stock at `AverageUnitPrice`, appending `OUT` / reversal `ADJUSTMENT` movements, and triggering `LowStock` alerts via `INotificationService`.
- `Controllers/MaterialUsageController.cs`, `ViewModels/UsageAndMovementViewModels.cs`, and flat construction UI views in `Views/MaterialUsage/` (`Index`, `Details`, `Create`, `Edit`, `Delete`), gated by `[RequirePermission(PermissionCatalog.CanRecordUsage)]` and project-scoped via `IProjectScopeService`.
- Strictly read-only `Controllers/StockMovementsController.cs` and `Views/StockMovements/Index.cshtml` filterable by project, material, movement type, and date range (zero Create/Edit/Delete actions).
- Sidebar links (**Material Usage**, **Stock Movements**) in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/MaterialUsageAndLedgerTests.cs` verifying read-only stock ledger enforcement, over-stock rejection, weighted-average cost deduction, safe reversal on Edit/Delete, and Site Manager scoping.

## [0.13.0] - 2026-11-27
### Added
- Extended `IInventoryService` / `InventoryService` with `UpdateMinimumThresholdAsync`, atomic `AdjustStockAsync` (enforcing `QuantityAvailable >= 0` and inserting `ADJUSTMENT` ledger movements), and automated Admin `LowStock` System + Email alerting via `INotificationService`.
- `Controllers/ProjectStockController.cs`, `ViewModels/ProjectStockViewModels.cs`, and flat construction UI views in `Views/ProjectStock/` (`Index` with project filter, Needs Reorder toggle, and amber/red row highlighting; `EditThreshold`; and `AdjustStock` gated by `[RequirePermission(PermissionCatalog.CanAdjustStock)]`).
- Sidebar **Project Stock** link in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/ProjectStockTests.cs` covering non-negative adjustment bounds, `ADJUSTMENT` movement insertion, `NeedsReorder` scoping/filtering, `[RequirePermission(CanAdjustStock)]`, and Admin `LowStock` notification creation.

## [0.12.0] - 2026-11-27
### Added
- `Services/InventoryService.cs` (`IInventoryService`, `InventoryService`) providing atomic database transactions for `RecordPurchaseAsync`, `UpdatePurchaseAsync`, and `DeletePurchaseAsync`: automatically upserting `project_material_stock`, recalculating weighted average unit prices across unit-price variations, inserting `IN` / reversal `ADJUSTMENT` rows in `material_stock_movements`, and blocking reversals/edits that would drive stock negative.
- `Controllers/MaterialPurchasesController.cs` and `ViewModels/PurchaseViewModels.cs` (`Index` with project/search/date-range filters, `Details`, `Create`, `Edit`, `Delete`), protected by `[RequirePermission(PermissionCatalog.CanRecordPurchases)]` and scoped per assigned project via `IProjectScopeService`.
- Flat industrial construction UI views in `Views/MaterialPurchases/` (`Index`, `Details`, `Create`, `Edit`, `Delete`) and sidebar **Material Purchases** link in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/InventoryPurchaseTests.cs` verifying weighted average price recalculation across multiple unit prices, non-negative reversal guards, and strict Site Manager project scoping.

## [0.11.0] - 2026-11-27
### Added
- `Controllers/SuppliersController.cs` and `ViewModels/SupplierViewModels.cs` implementing `Index` (search + status filters + order totals), `Details` (contact sheet + purchase history summary), `Create`, `Edit`, `ToggleStatus`, and `Delete` (soft delete with audit logging), guarded by `[RequirePermission(PermissionCatalog.CanManageSuppliers)]`.
- Flat industrial construction UI views in `Views/Suppliers/` (`Index`, `Details`, `Create`, `Edit`, `Delete`) and sidebar **Suppliers** link in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/SupplierTests.cs` validating supplier input annotations, duplicate prevention, status toggling, purchase history aggregation, and soft-delete hiding.

## [0.10.0] - 2026-11-27
### Added
- `Controllers/MaterialCategoriesController.cs` and `Views/MaterialCategories/` (`Index`, `Create`, `Edit`, `Delete`) with duplicate-name validation and referential integrity guard blocking deletion when active materials are linked.
- `Controllers/MaterialsController.cs` and `Views/Materials/` (`Index`, `Details`, `Create`, `Edit`, `Delete`, plus `ToggleStatus`) filterable by category, status, and search term, guarded by `[RequirePermission(PermissionCatalog.CanManageCatalog)]`, blocking deletion when active purchases or usage logs exist.
- `ViewModels/CatalogViewModels.cs` enforcing positive `CurrentPrice` validation and structured site stock balance display.
- Sidebar **Catalog** links (`Categories`, `Materials`) in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/CatalogTests.cs` covering positive `CurrentPrice` rules, category/material delete guards, soft-delete hiding, status toggles, and category filtering.

## [0.9.0] - 2026-11-27
### Added
- `Services/ProjectScopeService.cs` (`IProjectScopeService`, `ProjectScopeService`) restricting Site Managers to active `project_managers` assignments while giving Admins full project visibility.
- `Controllers/ProjectsController.cs` and `ViewModels/ProjectViewModels.cs` implementing full Projects CRUD (`Planning`, `Ongoing`, `Completed`, `Cancelled`), optional `Budget` tracking, `ExpectedEndDate >= StartDate` validation, `[RequirePermission(PermissionCatalog.CanManageProjects)]` guards on mutations, Assign/Remove Site Manager actions with soft-delete restore handling, and cancel/delete blocking guards when active stock movements or pending worker payments exist.
- Flat industrial construction UI views in `Views/Projects/` (`Index`, `Details`, `Create`, `Edit`, `Delete`) and sidebar `Projects` navigation link in `Views/Shared/_Layout.cshtml`.
- `SiteTrack.Tests/ProjectAndScopeTests.cs` validating schedule constraints, strict Site Manager project isolation, cancel/delete dependency guards, and cascading soft deletion with audit logging.

## [0.8.0] - 2026-11-27
### Added
- `Security/PermissionCatalog.cs` defining the 12 granular permissions (`CanManageUsers`, `CanManageProjects`, `CanManageCatalog`, `CanManageSuppliers`, `CanRecordPurchases`, `CanAdjustStock`, `CanRecordUsage`, `CanTransferMaterials`, `CanLogWastage`, `CanApprovePayments`, `CanManageTasks`, `CanExportReports`) and role defaults.
- `Security/PermissionAuthorization.cs` (`RequirePermissionAttribute`, `PermissionRequirement`, `PermissionPolicyProvider`, `PermissionAuthorizationHandler`) enforcing live database permission checks without requiring re-login after revocation.
- `Services/PermissionService.cs` (`IPermissionService`, `PermissionService`) for querying effective grants, seeding defaults, and updating `user_permissions` with `AuditLogs` recording (`UpdatePermissions`).
- `Controllers/PermissionsController.cs` (`/Permissions`, `/Permissions/Manage/{id}`) and `ViewModels/PermissionsViewModels.cs` plus flat construction-themed views (`Views/Permissions/Index.cshtml`, `Views/Permissions/Manage.cshtml`) and Admin sidebar/User links.
- Idempotent role-default permission seeding in `DbInitializer`, `UsersController.Create`, and fallback claim resolution in `AuthService.VerifyOtpAsync`.
- `SiteTrack.Tests/PermissionAuthorizationTests.cs` covering role defaults, dynamic policy resolution, immediate revocation enforcement with audit logging, and new-user permission seeding.

## [0.7.0] - 2026-11-27
### Added
- Built `IAuditService` / `AuditService` and Admin-only `AuditLogsController` (`Views/AuditLogs/Index.cshtml`) recording and filtering system/auth/user audit entries.
- Built Admin-only `UsersController` (`Index`, `Details`, `Create`, `Edit`, `ToggleStatus`, `Delete`) and Razor views with duplicate `Username`/`Email` validation, self-delete/deactivation guards, and UI-hidden soft deletion.
- Wired `IAuditService` into `AccountController` (`Auth` login/logout events) and added Administration links (`Users`, `Audit Logs`) to `_Layout.cshtml`.
- Added 4 xUnit tests in `SiteTrack.Tests/UsersAndAuditTests.cs` covering `[Authorize(Roles = "Admin")]`, duplicate checks, soft-delete hiding/login blocking, and self-lock prevention.

## [0.6.6] - 2026-11-27
### Added
- Built `DashboardController` (`[Authorize]`), `DashboardViewModel`, and `Views/Dashboard/Index.cshtml` Command Center featuring role-scoped KPI cards, Site Health Index ring, Chart.js budget & progress visualizations, active projects progress table, stock watchlist, recent movements, pending worker payouts, and action alerts.
- Updated `AccountController` post-OTP redirect and `_Layout.cshtml` / `_PublicLayout.cshtml` navigation to route authenticated users to `/Dashboard`.
- Added role-scoping tests in `SiteTrack.Tests/DashboardControllerTests.cs`.

## [0.6.5] - 2026-11-27
### Fixed
- Fixed `MailKitEmailService` TLS certificate hostname mismatch by connecting an IPv4 `Socket` directly and passing `smtp.gmail.com` to `SmtpClient.ConnectAsync(Socket, host, port, ...)`.
- Added live OTP delivery status banner and `/Account/OtpDeliveryStatus` polling on `VerifyOtp` so any background SMTP failure displays immediately on screen.
- Persisted ASP.NET Core DataProtection keys under git-ignored `SiteTrack/App_Data/DataProtectionKeys` to prevent antiforgery token decryption errors across Docker restarts.

## [0.6.4] - 2026-11-27
### Changed
- Redesigned UI tokens, `sitetrack-ui-design` skill, `docs/design-patterns.md`, and all Razor views onto a flat, gradient-free **Industrial Construction** palette (warm concrete `#F6F5F2`, structural charcoal `#1C2430`, construction safety amber `#D97706`, crisp `1px solid #E2E0D8` borders).
- Upgraded `Home/Index` with an editorial split hero, dark structural operational control ledger, numbered workflow module cards (`01`–`06`), and charcoal footer.

## [0.6.3] - 2026-11-27
### Changed
- Added `BackgroundEmailQueue` and `BackgroundEmailWorker` (`Channel<QueuedEmailNotification>`) so Login OTP redirects immediately without blocking on Gmail SMTP network latency.
- Configured `MailKitEmailService` with IPv4-first DNS resolution and a 15s timeout to prevent Docker IPv6 connection stalls.
- Optimized EF Core queries in `AuthService`, `NotificationService`, `NotificationsController`, and `NotificationBadgeViewComponent` (`AsNoTracking()`, indexed username/email lookups, selective projections, `ExecuteUpdateAsync` OTP invalidation, single-pass `HttpContext` unread count caching, and EF SQL command log level `Warning`).

## [0.6.2] - 2026-11-27
### Changed
- Updated seeded `admin` (`philbertshemagasana@gmail.com`) and `jmugisha` (`philbert.28279@auca.ac.rw`) email addresses in `DbInitializer` for live OTP testing.

## [0.6.1] - 2026-11-27
### Changed
- Redesigned public landing (`Home/Index`, `Home/Privacy`) and auth pages (`Account/Login`, `VerifyOtp`, `AccessDenied`) onto a dedicated `_PublicLayout.cshtml` website shell with top navigation bar, hero section, feature grid, role cards, and Sign In CTA (removing the dashboard sidebar from unauthenticated pages).

## [0.6.0] - 2026-11-27
### Added
- Configured Cookie Authentication (`Cookies` + temporary `OtpPending` scheme) in `Program.cs` and protected `NotificationsController` with `[Authorize]`.
- Implemented `IAuthService` and `AuthService` with BCrypt credential checks, active-user enforcement, cryptographic 6-digit single-use expiring OTP codes, and real Gmail SMTP delivery logged in `notification_logs`.
- Built `AccountController` (`Login`, `VerifyOtp`, `ResendOtp`, `Logout`, `AccessDenied`) and matching Razor views styled per `docs/design-patterns.md`.
- Added 5 xUnit tests in `SiteTrack.Tests/AuthServiceTests.cs` covering valid OTP login, wrong password, inactive user block, OTP reuse rejection, and OTP expiry rejection.

## [0.5.1] - 2026-11-26
### Fixed
- Updated `MailKitEmailService` to use `SmtpSendRequest` with `FormatOptions.Default` for `MailKit` `5.0.0` compatibility.

## [0.5.0] - 2026-11-26
### Added
- Added `SmtpOptions`, `IEmailService`, and `MailKitEmailService` for real Gmail SMTP (`smtp.gmail.com:587`) STARTTLS delivery with graceful unconfigured/error handling.
- Added `INotificationService` and `NotificationService` persisting `OTP`, `LowStock`, `TaskDeadline`, and `System` alerts to `notification_logs`.
- Built `NotificationsController`, `NotificationsIndexViewModel`, `Views/Notifications/Index.cshtml` (filters, mark-read actions, and test dispatch panel), and `NotificationBadgeViewComponent` wired into `_Layout.cshtml`.
- Added unit tests in `SiteTrack.Tests/NotificationServiceTests.cs` covering mock email success/failure, notification persistence, unread counts, and SMTP config fallback.

## [0.4.0] - 2026-11-26
### Added
- Vendored local `Chart.js` (`4.4.7`), `Bootstrap Icons` (`1.11.3`), and `.ttf` fonts into `SiteTrack/wwwroot/lib/` and `SiteTrack/wwwroot/fonts/` with zero external CDN dependencies.
- Implemented `SiteTrack/wwwroot/css/site.css` and `SiteTrack/wwwroot/js/site.js` matching `docs/design-patterns.md` tokens (`#F4F6FA` canvas, `#FFFFFF` cards, `#1D63ED` primary, `1px solid #E5E9F2` hairline borders, tabular numerals, and mobile `< 992px` off-canvas sidebar drawer).
- Built the shared `_Layout.cshtml` shell (`240px` sidebar, `60px` sticky header, `Ctrl+K` search, `TempData` alert banners) and updated `HomeController` / `Views/Home/Index.cshtml` to present the SiteTrack project introduction and live XAMPP database readiness status.

## [0.3.0] - 2026-11-26
### Added
- Created 25 EF Core domain models in `SiteTrack/Models/` (16 SRS core entities + 9 extension entities) with Data Annotations and `ISoftDeletable` / `IAuditableTimestamps`.
- Configured `SiteTrackDbContext` with relational foreign keys (`DeleteBehavior.Restrict`), unique constraints, check constraints, automatic UTC timestamps, and global soft-delete query filters (`!IsDeleted`).
- Generated `InitialCreate` EF Core migration, created and migrated `site_track_construction_manager_db` on local XAMPP MariaDB, exported `docs/schema.sql`, and seeded sample records via `DbInitializer`.
- Added xUnit tests in `SiteTrack.Tests/DatabaseSchemaTests.cs` verifying idempotent seeding, soft-delete hiding, and model Data Annotation validation.

## [0.2.1] - 2026-11-26
### Fixed
- Updated `SiteTrack/Properties/launchSettings.json` to bind `http://+:5000;http://+:8080` so `dotnet watch` exposes port `5000` properly from Docker.

## [0.2.0] - 2026-11-26
### Added
- Created `SiteTrack.sln`, ASP.NET Core MVC project `SiteTrack` (`net10.0`), and xUnit project `SiteTrack.Tests`.
- Installed NuGet packages: `Pomelo.EntityFrameworkCore.MySql` (`9.0.0`), `Microsoft.EntityFrameworkCore.Design` (`9.0.0`), `BCrypt.Net-Next`, `MailKit`, `QuestPDF`, `ClosedXML`, and `Microsoft.EntityFrameworkCore.InMemory`.
- Configured `SiteTrack/appsettings.json` (`host.docker.internal:3306` targeting `site_track_construction_manager_db`), `SiteTrack/appsettings.Example.json`, and `SiteTrack/wwwroot/uploads/.gitkeep`.
- Verified solution build, test execution, and HTTP 200 startup on port `5000` inside Docker.

## [0.1.0] - 2026-11-26
### Added
- Initialized project planning and governance documentation (`plan.md`, `docs/student-guide.md`, `docs/design-patterns.md`, `docs/phase-by-phase-plan.md`).
- Added workspace skills (`grill-me`, `phase-by-phase`, `versioning-workflow`, `sitetrack-ui-design`).
