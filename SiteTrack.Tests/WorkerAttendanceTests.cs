using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Controllers;
using SiteTrack.Data;
using SiteTrack.Models;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Tests;

public class WorkerAttendanceTests
{
    private static SiteTrackDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<SiteTrackDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new SiteTrackDbContext(options);
    }

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    [Fact]
    public async Task RecordAttendanceAsync_RejectsInactiveWorker_AndRejectsDuplicatePerProjectDay()
    {
        await using var db = CreateContext(nameof(RecordAttendanceAsync_RejectsInactiveWorker_AndRejectsDuplicatePerProjectDay));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var project = await db.Projects.FirstAsync();
        var workerType = await db.WorkerTypes.FirstAsync();

        var inactiveWorker = new SiteWorker
        {
            WorkerTypeId = workerType.Id,
            FullName = "Inactive Laborer",
            DailyRate = 4000m,
            Status = "Inactive"
        };
        var activeWorker = new SiteWorker
        {
            WorkerTypeId = workerType.Id,
            FullName = "Active Laborer",
            DailyRate = 4500m,
            Status = "Active"
        };
        db.SiteWorkers.AddRange(inactiveWorker, activeWorker);
        await db.SaveChangesAsync();

        var labor = new LaborService(db, new AuditService(db));
        var targetDate = DateTime.UtcNow.Date.AddDays(10);

        // Inactive worker rejected.
        var inactiveAttempt = await labor.RecordAttendanceAsync(
            new AttendanceInput(project.Id, inactiveWorker.Id, targetDate, "Present", "Formwork"),
            admin.Id);
        Assert.False(inactiveAttempt.Success);

        // Active worker first mark succeeds.
        var firstMark = await labor.RecordAttendanceAsync(
            new AttendanceInput(project.Id, activeWorker.Id, targetDate, "Present", "Formwork"),
            admin.Id);
        Assert.True(firstMark.Success);

        // Duplicate same worker, project, and date rejected.
        var duplicateAttempt = await labor.RecordAttendanceAsync(
            new AttendanceInput(project.Id, activeWorker.Id, targetDate, "Half-Day", "Afternoon"),
            admin.Id);
        Assert.False(duplicateAttempt.Success);

        // Clean delete + re-record on same date succeeds cleanly.
        var deleted = await labor.DeleteAttendanceAsync(firstMark.EntityId!.Value, admin.Id);
        Assert.True(deleted.Success);

        var restoredMark = await labor.RecordAttendanceAsync(
            new AttendanceInput(project.Id, activeWorker.Id, targetDate, "Present", "Re-marked"),
            admin.Id);
        Assert.True(restoredMark.Success);
    }

    [Fact]
    public async Task BulkMarkAttendanceAsync_PersistsMultipleEntriesInOneCall_AndEnforcesUniqueness()
    {
        await using var db = CreateContext(nameof(BulkMarkAttendanceAsync_PersistsMultipleEntriesInOneCall_AndEnforcesUniqueness));
        await DbInitializer.SeedAsync(db);

        var manager = await db.Users.FirstAsync(u => u.Username == "jmugisha");
        var assignedProjectId = await db.ProjectManagers
            .Where(pm => pm.UserId == manager.Id && pm.Status == "Active")
            .Select(pm => pm.ProjectId)
            .FirstAsync();
        var activeWorkers = await db.SiteWorkers.Where(w => w.Status == "Active").Take(3).ToListAsync();

        var labor = new LaborService(db, new AuditService(db));
        var bulkDate = DateTime.UtcNow.Date.AddDays(11);

        var entries = new List<BulkAttendanceEntryInput>
        {
            new(activeWorkers[0].Id, "Present", "Block wall"),
            new(activeWorkers[1].Id, "Half-Day", "Material carry"),
            new(activeWorkers[2].Id, "Absent", "Excused")
        };

        var result = await labor.BulkMarkAttendanceAsync(
            new BulkAttendanceInput(assignedProjectId, bulkDate, entries),
            manager.Id);

        Assert.True(result.Success);
        Assert.Equal(3, result.AffectedCount);

        var countSaved = await db.WorkerAttendances
            .CountAsync(a => a.ProjectId == assignedProjectId && a.WorkDate == bulkDate);
        Assert.Equal(3, countSaved);

        // Re-submitting same workers for same project & date is rejected cleanly.
        var dupBulk = await labor.BulkMarkAttendanceAsync(
            new BulkAttendanceInput(assignedProjectId, bulkDate, entries),
            manager.Id);
        Assert.False(dupBulk.Success);
    }

    [Fact]
    public async Task WorkerAttendanceController_SiteManager_CannotMarkUnassignedProject()
    {
        await using var db = CreateContext(nameof(WorkerAttendanceController_SiteManager_CannotMarkUnassignedProject));
        await DbInitializer.SeedAsync(db);

        var manager = await db.Users.FirstAsync(u => u.Username == "jmugisha");
        var assignedProjectId = await db.ProjectManagers
            .Where(pm => pm.UserId == manager.Id && pm.Status == "Active")
            .Select(pm => pm.ProjectId)
            .FirstAsync();
        var otherProject = await db.Projects.FirstAsync(p => p.Id != assignedProjectId);
        var worker = await db.SiteWorkers.FirstAsync(w => w.Status == "Active");

        var controller = new WorkerAttendanceController(
            db,
            new ProjectScopeService(db),
            new LaborService(db, new AuditService(db)));

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, manager.Id.ToString()),
                new Claim(ClaimTypes.Role, manager.Role)
            }, "Cookies"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new StubTempDataProvider());

        var result = await controller.Create(new WorkerAttendanceFormViewModel
        {
            ProjectId = otherProject.Id,
            WorkerId = worker.Id,
            WorkDate = DateTime.UtcNow.Date,
            AttendanceStatus = "Present"
        });

        Assert.IsType<ForbidResult>(result);
    }
}
