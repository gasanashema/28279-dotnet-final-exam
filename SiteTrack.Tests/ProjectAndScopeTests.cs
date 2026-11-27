using System.ComponentModel.DataAnnotations;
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

public class ProjectAndScopeTests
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

    private static ProjectsController CreateController(SiteTrackDbContext db, User actor)
    {
        var scopeService = new ProjectScopeService(db);
        var auditService = new AuditService(db);
        var permissionService = new PermissionService(db, auditService);
        var controller = new ProjectsController(db, scopeService, auditService, permissionService);

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, actor.Id.ToString()),
                new Claim(ClaimTypes.Role, actor.Role)
            }, "Cookies"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new StubTempDataProvider());
        return controller;
    }

    [Fact]
    public void ProjectFormViewModel_ExpectedEndBeforeStartDate_FailsValidation()
    {
        var vm = new ProjectFormViewModel
        {
            ProjectName = "Invalid Schedule Site",
            Location = "Kigali",
            StartDate = new DateTime(2026, 6, 10),
            ExpectedEndDate = new DateTime(2026, 6, 1),
            Status = "Planning",
            Budget = 50_000_000m
        };

        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(vm, new ValidationContext(vm), results, validateAllProperties: true);

        Assert.False(valid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(ProjectFormViewModel.ExpectedEndDate)));
    }

    [Fact]
    public async Task SiteManager_IndexDetailsAndAssignments_EnforceStrictProjectScoping()
    {
        await using var db = CreateContext(nameof(SiteManager_IndexDetailsAndAssignments_EnforceStrictProjectScoping));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var manager1 = await db.Users.FirstAsync(u => u.Username == "jmugisha");
        var assignedProjectId = await db.ProjectManagers
            .Where(pm => pm.UserId == manager1.Id && pm.Status == "Active")
            .Select(pm => pm.ProjectId)
            .FirstAsync();
        var otherProject = await db.Projects.FirstAsync(p => p.Id != assignedProjectId);

        var managerCtrl = CreateController(db, manager1);
        var indexResult = Assert.IsType<ViewResult>(await managerCtrl.Index(null, null));
        var indexVm = Assert.IsType<ProjectIndexViewModel>(indexResult.Model);

        Assert.Single(indexVm.Projects);
        Assert.Equal(assignedProjectId, indexVm.Projects[0].Id);

        // SiteManager cannot view unassigned project details.
        var forbiddenResult = await managerCtrl.Details(otherProject.Id);
        Assert.IsType<ForbidResult>(forbiddenResult);

        // Admin assigns manager1 to otherProject -> SiteManager now has access.
        var adminCtrl = CreateController(db, admin);
        await adminCtrl.AssignManager(otherProject.Id, manager1.Id);
        Assert.IsType<ViewResult>(await managerCtrl.Details(otherProject.Id));

        // Admin removes manager1 -> SiteManager loses access immediately; re-assign restores cleanly.
        var assignment = await db.ProjectManagers
            .FirstAsync(pm => pm.ProjectId == otherProject.Id && pm.UserId == manager1.Id);
        await adminCtrl.RemoveManager(otherProject.Id, assignment.Id);
        Assert.IsType<ForbidResult>(await managerCtrl.Details(otherProject.Id));

        await adminCtrl.AssignManager(otherProject.Id, manager1.Id);
        Assert.IsType<ViewResult>(await managerCtrl.Details(otherProject.Id));
    }

    [Fact]
    public async Task CancelOrDelete_WithActiveStockMovementsOrPendingPayments_IsBlocked()
    {
        await using var db = CreateContext(nameof(CancelOrDelete_WithActiveStockMovementsOrPendingPayments_IsBlocked));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var projectWithActivity = await db.Projects
            .FirstAsync(p => db.MaterialStockMovements.Any(m => m.ProjectId == p.Id));

        var adminCtrl = CreateController(db, admin);

        // Blocking cancellation via Edit.
        var editResult = await adminCtrl.Edit(projectWithActivity.Id, new ProjectFormViewModel
        {
            Id = projectWithActivity.Id,
            ProjectName = projectWithActivity.ProjectName,
            Location = projectWithActivity.Location,
            Description = projectWithActivity.Description,
            StartDate = projectWithActivity.StartDate,
            ExpectedEndDate = projectWithActivity.ExpectedEndDate,
            Status = "Cancelled",
            Budget = projectWithActivity.Budget
        });

        var editView = Assert.IsType<ViewResult>(editResult);
        Assert.False(adminCtrl.ModelState.IsValid);
        Assert.True(adminCtrl.ModelState.ContainsKey(nameof(ProjectFormViewModel.Status)));

        // Blocking deletion via DeleteConfirmed.
        var deleteResult = await adminCtrl.DeleteConfirmed(projectWithActivity.Id);
        var deleteView = Assert.IsType<ViewResult>(deleteResult);
        Assert.Equal("Delete", deleteView.ViewName);
        Assert.NotNull(await db.Projects.FirstOrDefaultAsync(p => p.Id == projectWithActivity.Id));
    }

    [Fact]
    public async Task DeleteConfirmed_CleanProject_SoftDeletesProjectAssignmentsAndLogsAudit()
    {
        await using var db = CreateContext(nameof(DeleteConfirmed_CleanProject_SoftDeletesProjectAssignmentsAndLogsAudit));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var manager = await db.Users.FirstAsync(u => u.Role == "SiteManager");
        var adminCtrl = CreateController(db, admin);

        await adminCtrl.Create(new ProjectFormViewModel
        {
            ProjectName = "Remera Depot Annex",
            Location = "Gasabo, Kigali",
            StartDate = DateTime.UtcNow.Date,
            ExpectedEndDate = DateTime.UtcNow.Date.AddMonths(3),
            Status = "Planning",
            Budget = 12_500_000m
        });

        var cleanProject = await db.Projects.FirstAsync(p => p.ProjectName == "Remera Depot Annex");
        await adminCtrl.AssignManager(cleanProject.Id, manager.Id);

        var deleteRedirect = await adminCtrl.DeleteConfirmed(cleanProject.Id);
        var redirect = Assert.IsType<RedirectToActionResult>(deleteRedirect);
        Assert.Equal("Index", redirect.ActionName);

        Assert.Null(await db.Projects.FirstOrDefaultAsync(p => p.Id == cleanProject.Id));
        var rawDeleted = await db.Projects.IgnoreQueryFilters().FirstAsync(p => p.Id == cleanProject.Id);
        Assert.True(rawDeleted.IsDeleted);
        Assert.False(await db.ProjectManagers.AnyAsync(pm => pm.ProjectId == cleanProject.Id));

        Assert.True(await db.AuditLogs.AnyAsync(a => a.Action == "Delete" && a.EntityName == "Project" && a.EntityId == cleanProject.Id));
    }
}
