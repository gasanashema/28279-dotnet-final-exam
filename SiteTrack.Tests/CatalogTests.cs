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

public class CatalogTests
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

    private static (MaterialCategoriesController CategoriesCtrl, MaterialsController MaterialsCtrl) CreateControllers(
        SiteTrackDbContext db,
        int actorId)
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
        var tempData = new TempDataDictionary(httpContext, new StubTempDataProvider());

        var categoriesCtrl = new MaterialCategoriesController(db, audit)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = tempData
        };

        var materialsCtrl = new MaterialsController(db, audit)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = tempData
        };

        return (categoriesCtrl, materialsCtrl);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-500, false)]
    [InlineData(12500, true)]
    public void MaterialFormViewModel_CurrentPrice_MustBePositive(decimal price, bool expectedValid)
    {
        var vm = new MaterialFormViewModel
        {
            CategoryId = 1,
            MaterialName = "Cement Bag",
            Unit = "Bag",
            CurrentPrice = price,
            Status = "Active"
        };

        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(vm, new ValidationContext(vm), results, validateAllProperties: true);

        Assert.Equal(expectedValid, isValid);
    }

    [Fact]
    public async Task CategoryDelete_WithLinkedMaterials_IsBlocked_CleanCategory_SoftDeletes()
    {
        await using var db = CreateContext(nameof(CategoryDelete_WithLinkedMaterials_IsBlocked_CleanCategory_SoftDeletes));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var (catCtrl, _) = CreateControllers(db, admin.Id);

        var linkedCatId = await db.Materials.Select(m => m.CategoryId).FirstAsync();
        var blockedResult = Assert.IsType<ViewResult>(await catCtrl.DeleteConfirmed(linkedCatId));
        Assert.Equal("Delete", blockedResult.ViewName);
        Assert.False(catCtrl.ModelState.IsValid);
        Assert.NotNull(await db.MaterialCategories.FirstOrDefaultAsync(c => c.Id == linkedCatId));

        // Simulate a fresh HTTP request controller with clean ModelState for creating a separate clean category.
        var (createCatCtrl, _) = CreateControllers(db, admin.Id);
        var createRedirect = Assert.IsType<RedirectToActionResult>(await createCatCtrl.Create(new MaterialCategoryFormViewModel
        {
            CategoryName = "Waterproofing Membranes",
            Description = "Unused category"
        }));
        Assert.Equal("Index", createRedirect.ActionName);
        var cleanCat = await db.MaterialCategories.FirstAsync(c => c.CategoryName == "Waterproofing Membranes");

        var (deleteCatCtrl, _) = CreateControllers(db, admin.Id);
        var deleteRedirect = Assert.IsType<RedirectToActionResult>(await deleteCatCtrl.DeleteConfirmed(cleanCat.Id));
        Assert.Equal("Index", deleteRedirect.ActionName);
        Assert.Null(await db.MaterialCategories.FirstOrDefaultAsync(c => c.Id == cleanCat.Id));
        Assert.True((await db.MaterialCategories.IgnoreQueryFilters().FirstAsync(c => c.Id == cleanCat.Id)).IsDeleted);
    }

    [Fact]
    public async Task MaterialDelete_WithPurchasesOrUsage_IsBlocked_CleanMaterial_SoftDeletesAndVanishesFromIndex()
    {
        await using var db = CreateContext(nameof(MaterialDelete_WithPurchasesOrUsage_IsBlocked_CleanMaterial_SoftDeletesAndVanishesFromIndex));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var (_, matCtrl) = CreateControllers(db, admin.Id);

        var referencedMaterialId = await db.MaterialPurchases.Select(p => p.MaterialId).FirstAsync();
        var blockedResult = Assert.IsType<ViewResult>(await matCtrl.DeleteConfirmed(referencedMaterialId));
        Assert.Equal("Delete", blockedResult.ViewName);
        Assert.False(matCtrl.ModelState.IsValid);

        // Fresh request controller for creating & deleting an unreferenced material.
        var (_, freshMatCtrl) = CreateControllers(db, admin.Id);
        var category = await db.MaterialCategories.FirstAsync();
        var createRedirect = Assert.IsType<RedirectToActionResult>(await freshMatCtrl.Create(new MaterialFormViewModel
        {
            CategoryId = category.Id,
            MaterialName = "Temporary Formwork Oil",
            Unit = "Liter",
            CurrentPrice = 4200m,
            Status = "Active"
        }));
        Assert.Equal("Index", createRedirect.ActionName);

        var cleanMat = await db.Materials.FirstAsync(m => m.MaterialName == "Temporary Formwork Oil");
        await freshMatCtrl.DeleteConfirmed(cleanMat.Id);

        Assert.Null(await db.Materials.FirstOrDefaultAsync(m => m.Id == cleanMat.Id));

        var indexResult = Assert.IsType<ViewResult>(await freshMatCtrl.Index(null, null, null));
        var indexVm = Assert.IsType<MaterialsIndexViewModel>(indexResult.Model);
        Assert.DoesNotContain(indexVm.Materials, m => m.Id == cleanMat.Id);
    }

    [Fact]
    public async Task MaterialsController_CategoryFilterAndToggleStatus_WorkAccurately()
    {
        await using var db = CreateContext(nameof(MaterialsController_CategoryFilterAndToggleStatus_WorkAccurately));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var (_, matCtrl) = CreateControllers(db, admin.Id);

        var targetCategoryId = await db.Materials.Select(m => m.CategoryId).FirstAsync();
        var filteredResult = Assert.IsType<ViewResult>(await matCtrl.Index(null, targetCategoryId, "Active"));
        var filteredVm = Assert.IsType<MaterialsIndexViewModel>(filteredResult.Model);

        Assert.NotEmpty(filteredVm.Materials);
        Assert.All(filteredVm.Materials, m =>
        {
            Assert.Equal(targetCategoryId, m.CategoryId);
            Assert.Equal("Active", m.Status);
        });

        var mat = filteredVm.Materials[0];
        await matCtrl.ToggleStatus(mat.Id);

        var updated = await db.Materials.AsNoTracking().FirstAsync(m => m.Id == mat.Id);
        Assert.Equal("Inactive", updated.Status);
    }
}
