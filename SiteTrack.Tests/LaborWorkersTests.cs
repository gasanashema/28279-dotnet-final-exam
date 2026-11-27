using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Controllers;
using SiteTrack.Data;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Tests;

public class LaborWorkersTests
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

    private static (WorkerTypesController TypesCtrl, SiteWorkersController WorkersCtrl) CreateControllers(
        SiteTrackDbContext db,
        int actorId,
        string role = "Admin")
    {
        var audit = new AuditService(db);
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, actorId.ToString()),
                new Claim(ClaimTypes.Role, role)
            }, "Cookies"))
        };
        var tempData = new TempDataDictionary(httpContext, new StubTempDataProvider());

        return (
            new WorkerTypesController(db, audit)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                TempData = tempData
            },
            new SiteWorkersController(db, audit)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                TempData = tempData
            }
        );
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-2500, false)]
    [InlineData(7500, true)]
    public void SiteWorkerFormViewModel_DailyRate_MustBePositiveWhenProvided(decimal dailyRate, bool expectedValid)
    {
        var vm = new SiteWorkerFormViewModel
        {
            WorkerTypeId = 1,
            FullName = "Test Worker",
            DailyRate = dailyRate,
            Status = "Active"
        };

        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(vm, new ValidationContext(vm), results, validateAllProperties: true);

        Assert.Equal(expectedValid, isValid);
    }

    [Fact]
    public async Task WorkerTypesController_BlocksDeleteWithLinkedWorkers_AndSoftDeletesCleanType()
    {
        await using var db = CreateContext(nameof(WorkerTypesController_BlocksDeleteWithLinkedWorkers_AndSoftDeletesCleanType));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var (typesCtrl, _) = CreateControllers(db, admin.Id);

        var usedTypeId = await db.SiteWorkers.Select(w => w.WorkerTypeId).FirstAsync();
        var blocked = Assert.IsType<ViewResult>(await typesCtrl.DeleteConfirmed(usedTypeId));
        Assert.Equal("Delete", blocked.ViewName);
        Assert.False(typesCtrl.ModelState.IsValid);

        var (freshTypesCtrl, _) = CreateControllers(db, admin.Id);
        await freshTypesCtrl.Create(new WorkerTypeFormViewModel
        {
            TypeName = "Glazier",
            DefaultDailyRate = 11000m,
            Description = "Glass panel fitter"
        });
        var cleanType = await db.WorkerTypes.FirstAsync(wt => wt.TypeName == "Glazier");

        var redirect = Assert.IsType<RedirectToActionResult>(await freshTypesCtrl.DeleteConfirmed(cleanType.Id));
        Assert.Equal("Index", redirect.ActionName);
        Assert.Null(await db.WorkerTypes.FirstOrDefaultAsync(wt => wt.Id == cleanType.Id));
        Assert.True((await db.WorkerTypes.IgnoreQueryFilters().FirstAsync(wt => wt.Id == cleanType.Id)).IsDeleted);
    }

    [Fact]
    public async Task SiteWorkersController_PrefillsRateServerSideAllowsOverrideToggleAndSoftDelete()
    {
        await using var db = CreateContext(nameof(SiteWorkersController_PrefillsRateServerSideAllowsOverrideToggleAndSoftDelete));
        await DbInitializer.SeedAsync(db);

        var manager = await db.Users.FirstAsync(u => u.Username == "jmugisha");
        var (_, workersCtrl) = CreateControllers(db, manager.Id, manager.Role);

        var wt = await db.WorkerTypes.FirstAsync();

        // Server fallback when DailyRate is omitted.
        var redirect1 = Assert.IsType<RedirectToActionResult>(await workersCtrl.Create(new SiteWorkerFormViewModel
        {
            WorkerTypeId = wt.Id,
            FullName = "Auto Rate Worker",
            DailyRate = null,
            Status = "Active"
        }));
        Assert.Equal("Index", redirect1.ActionName);

        var autoWorker = await db.SiteWorkers.FirstAsync(w => w.FullName == "Auto Rate Worker");
        Assert.Equal(wt.DefaultDailyRate, autoWorker.DailyRate);

        // Manual override preserved.
        var (_, workersCtrl2) = CreateControllers(db, manager.Id, manager.Role);
        await workersCtrl2.Create(new SiteWorkerFormViewModel
        {
            WorkerTypeId = wt.Id,
            FullName = "Custom Rate Worker",
            DailyRate = wt.DefaultDailyRate + 1500m,
            Status = "Active"
        });
        var customWorker = await db.SiteWorkers.FirstAsync(w => w.FullName == "Custom Rate Worker");
        Assert.Equal(wt.DefaultDailyRate + 1500m, customWorker.DailyRate);

        // ToggleStatus & Soft Delete hide from Index.
        await workersCtrl2.ToggleStatus(customWorker.Id);
        Assert.Equal("Inactive", (await db.SiteWorkers.AsNoTracking().FirstAsync(w => w.Id == customWorker.Id)).Status);

        await workersCtrl2.DeleteConfirmed(customWorker.Id);
        Assert.Null(await db.SiteWorkers.FirstOrDefaultAsync(w => w.Id == customWorker.Id));

        var indexResult = Assert.IsType<ViewResult>(await workersCtrl2.Index(null, null, null));
        var indexVm = Assert.IsType<SiteWorkersIndexViewModel>(indexResult.Model);
        Assert.DoesNotContain(indexVm.Workers, w => w.Id == customWorker.Id);
    }
}
