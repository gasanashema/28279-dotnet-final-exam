# SiteTrack Construction Manager — Implementation Plan Tracker

- **Student:** Shema Philbert Gasana (ID: 28279)
- **Tech Stack:** ASP.NET Core MVC (`.NET 10.0`), C#, Razor Views, Entity Framework Core (`Pomelo.EntityFrameworkCore.MySql`), Local XAMPP MySQL/MariaDB (`site_track_construction_manager_db`), Gmail SMTP (`MailKit`), `QuestPDF`, `ClosedXML`, `BCrypt.Net-Next`
- **Design System:** [docs/design-patterns.md](./design-patterns.md) (`sitetrack-ui-design`)
- **Detailed Phases:** [docs/phase-by-phase-plan.md](./phase-by-phase-plan.md)

## Milestone Checklist
- [x] `v0.2.0` — Git Repo, Solution & Docker/XAMPP Foundation
- [x] `v0.3.0` — Domain Models (24 entities), EF Core DbContext, XAMPP Migration & Seed Data
- [x] `v0.4.0` — Base UI Shell (`_Layout`), Design Tokens & Public `Home/Index`
- [x] `v0.5.0` — Real Gmail SMTP Service & Notification Logging
- [x] `v0.6.0` — Cookie Authentication & Real Email OTP Login Flow
- [ ] `v0.7.0` — User Management CRUD & System Audit Log Baseline
- [ ] `v0.8.0` — Granular Permissions Matrix & Authorization Policies
- [ ] `v0.9.0` — Projects CRUD, Budget Field & Site Manager Assignments
- [ ] `v0.10.0` — Material Categories & Materials Catalog CRUD
- [ ] `v0.11.0` — Supplier Directory CRUD & Purchase History
- [ ] `v0.12.0` — Material Purchases & Weighted Average Unit Price Engine
- [ ] `v0.13.0` — Real-Time Project Stock, Low-Stock Alerts & Adjustments
- [ ] `v0.14.0` — Daily Material Usage & Read-Only Stock Audit Trail
- [ ] `v0.15.0` — Inter-Project Material Transfers
- [ ] `v0.16.0` — Material Wastage Tracking with Supporting Evidence
- [ ] `v0.17.0` — Worker Types & Site Workers (*Umubyizi*) CRUD
- [ ] `v0.18.0` — Worker Attendance & Bulk Daily Attendance Sheet
- [ ] `v0.19.0` — Worker Payments (1:1 `PRESENT` Guard) & Batch Settlement
- [ ] `v0.20.0` — Site Activities & Daily Site Reports with Photo Evidence
- [ ] `v0.21.0` — Project Task Assignment, Deadlines & Overdue Alerts
- [ ] `v0.22.0` — Reference Bento Dashboard, Chart.js Analytics & Forecasting
- [ ] `v0.23.0` — Report Exports (PDF, Excel, CSV) & Automated Scheduled Reports
- [ ] `v0.24.0` — Offline PWA Data Entry & Sync + Mobile Responsiveness Audit
- [ ] `v1.0.0` — Full Verification Suite & 3–5 Page Project Report
