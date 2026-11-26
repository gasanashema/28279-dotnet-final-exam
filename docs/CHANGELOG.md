# Changelog

All notable changes to **SiteTrack Construction Manager** will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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
