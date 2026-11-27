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

public class SupplierTests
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

    private static SuppliersController CreateController(SiteTrackDbContext db, int actorId)
    {
        var audit = new AuditService(db);
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, actorId.ToString()),
                new Claim(ClaimTypes.Role, "Admin")
            }, "Cookies"))
        };

        return new SuppliersController(db, audit)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, new StubTempDataProvider())
        };
    }

    [Fact]
    public void SupplierFormViewModel_InvalidEmailOrBlankName_FailsValidation()
    {
        var vm = new SupplierFormViewModel
        {
            SupplierName = "",
            Email = "not-an-email",
            Status = "Active"
        };

        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(vm, new ValidationContext(vm), results, validateAllProperties: true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(SupplierFormViewModel.SupplierName)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(SupplierFormViewModel.Email)));
    }

    [Fact]
    public async Task SuppliersController_CreateEditToggleAndDetailsHistory_WorkCorrectly()
    {
        await using var db = CreateContext(nameof(SuppliersController_CreateEditToggleAndDetailsHistory_WorkCorrectly));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");

        // Details shows seeded purchase history for seeded supplier.
        var seededSupplier = await db.Suppliers
            .FirstAsync(s => db.MaterialPurchases.Any(mp => mp.SupplierId == s.Id));

        var detailsCtrl = CreateController(db, admin.Id);
        var detailsView = Assert.IsType<ViewResult>(await detailsCtrl.Details(seededSupplier.Id));
        var detailsVm = Assert.IsType<SupplierDetailsViewModel>(detailsView.Model);
        Assert.True(detailsVm.PurchaseCount > 0);
        Assert.True(detailsVm.TotalPurchasedValue > 0);

        // Create new supplier and duplicate rejection.
        var createCtrl = CreateController(db, admin.Id);
        var createRedirect = Assert.IsType<RedirectToActionResult>(await createCtrl.Create(new SupplierFormViewModel
        {
            SupplierName = "Muhima Hardware Traders",
            ContactPerson = "Alice Mukamana",
            Phone = "+250788445566",
            Email = "sales@muhimahardware.rw",
            Location = "Nyarugenge, Kigali",
            MaterialsSupplied = "Fasteners, Plywood",
            Status = "Active"
        }));
        Assert.Equal("Index", createRedirect.ActionName);

        var created = await db.Suppliers.FirstAsync(s => s.SupplierName == "Muhima Hardware Traders");
        var dupCtrl = CreateController(db, admin.Id);
        var dupView = Assert.IsType<ViewResult>(await dupCtrl.Create(new SupplierFormViewModel
        {
            SupplierName = "muhima hardware traders",
            Status = "Active"
        }));
        Assert.False(dupCtrl.ModelState.IsValid);

        // ToggleStatus switches Active -> Inactive.
        var toggleCtrl = CreateController(db, admin.Id);
        await toggleCtrl.ToggleStatus(created.Id);
        var afterToggle = await db.Suppliers.AsNoTracking().FirstAsync(s => s.Id == created.Id);
        Assert.Equal("Inactive", afterToggle.Status);
    }

    [Fact]
    public async Task SuppliersController_Delete_SoftDeletesAndHidesFromIndex()
    {
        await using var db = CreateContext(nameof(SuppliersController_Delete_SoftDeletesAndHidesFromIndex));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");

        var createCtrl = CreateController(db, admin.Id);
        await createCtrl.Create(new SupplierFormViewModel
        {
            SupplierName = "Disposable Sand Vendor",
            Location = "Kamonyi",
            Status = "Active"
        });
        var supplier = await db.Suppliers.FirstAsync(s => s.SupplierName == "Disposable Sand Vendor");

        var delCtrl = CreateController(db, admin.Id);
        var redirect = Assert.IsType<RedirectToActionResult>(await delCtrl.DeleteConfirmed(supplier.Id));
        Assert.Equal("Index", redirect.ActionName);

        Assert.Null(await db.Suppliers.FirstOrDefaultAsync(s => s.Id == supplier.Id));
        Assert.True((await db.Suppliers.IgnoreQueryFilters().FirstAsync(s => s.Id == supplier.Id)).IsDeleted);

        var indexCtrl = CreateController(db, admin.Id);
        var indexView = Assert.IsType<ViewResult>(await indexCtrl.Index(null, null));
        var indexVm = Assert.IsType<SuppliersIndexViewModel>(indexView.Model);
        Assert.DoesNotContain(indexVm.Suppliers, s => s.Id == supplier.Id);
    }
}
