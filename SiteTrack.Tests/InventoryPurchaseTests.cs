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

public class InventoryPurchaseTests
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
    public async Task RecordPurchaseAsync_CalculatesWeightedAverageAcrossMultipleUnitPrices_AndLogsInMovement()
    {
        await using var db = CreateContext(nameof(RecordPurchaseAsync_CalculatesWeightedAverageAcrossMultipleUnitPrices_AndLogsInMovement));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var project = await db.Projects.FirstAsync();
        var category = await db.MaterialCategories.FirstAsync();
        var supplier = await db.Suppliers.FirstAsync();

        var newMaterial = new Material
        {
            CategoryId = category.Id,
            MaterialName = "Steel Wire Mesh",
            Unit = "Roll",
            CurrentPrice = 10000m,
            Status = "Active"
        };
        db.Materials.Add(newMaterial);
        await db.SaveChangesAsync();

        var inventory = new InventoryService(db, new AuditService(db));

        // First purchase: 100 units @ 10,000 => Qty = 100, Avg = 10,000
        var r1 = await inventory.RecordPurchaseAsync(
            new PurchaseInput(project.Id, newMaterial.Id, supplier.Id, null, 100m, 10000m, DateTime.UtcNow.Date),
            admin.Id);
        Assert.True(r1.Success);

        var stockAfter1 = await db.ProjectMaterialStocks
            .AsNoTracking()
            .FirstAsync(s => s.ProjectId == project.Id && s.MaterialId == newMaterial.Id);
        Assert.Equal(100m, stockAfter1.QuantityAvailable);
        Assert.Equal(10000m, stockAfter1.AverageUnitPrice);

        // Second purchase: 50 units @ 13,000 => (1,000,000 + 650,000) / 150 = 11,000
        var r2 = await inventory.RecordPurchaseAsync(
            new PurchaseInput(project.Id, newMaterial.Id, null, "Cash Vendor", 50m, 13000m, DateTime.UtcNow.Date),
            admin.Id);
        Assert.True(r2.Success);

        var stockAfter2 = await db.ProjectMaterialStocks
            .AsNoTracking()
            .FirstAsync(s => s.ProjectId == project.Id && s.MaterialId == newMaterial.Id);
        Assert.Equal(150m, stockAfter2.QuantityAvailable);
        Assert.Equal(11000m, stockAfter2.AverageUnitPrice);

        var inMovements = await db.MaterialStockMovements
            .Where(m => m.ProjectId == project.Id && m.MaterialId == newMaterial.Id && m.MovementType == "IN")
            .ToListAsync();
        Assert.Equal(2, inMovements.Count);
        Assert.Equal(supplier.SupplierName, (await db.MaterialPurchases.FirstAsync(p => p.Id == r1.EntityId)).SupplierName);
    }

    [Fact]
    public async Task UpdateAndDeletePurchaseAsync_EnforceNonNegativeStockAndReverseCleanly()
    {
        await using var db = CreateContext(nameof(UpdateAndDeletePurchaseAsync_EnforceNonNegativeStockAndReverseCleanly));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var project = await db.Projects.FirstAsync();
        var category = await db.MaterialCategories.FirstAsync();
        var material = new Material
        {
            CategoryId = category.Id,
            MaterialName = "Roofing Iron Sheets",
            Unit = "Sheet",
            CurrentPrice = 8000m,
            Status = "Active"
        };
        db.Materials.Add(material);
        await db.SaveChangesAsync();

        var inventory = new InventoryService(db, new AuditService(db));
        var created = await inventory.RecordPurchaseAsync(
            new PurchaseInput(project.Id, material.Id, null, "RoofCo", 100m, 8000m, DateTime.UtcNow.Date),
            admin.Id);
        Assert.True(created.Success);

        // Simulate 70 units consumed, leaving 30 in stock.
        var stock = await db.ProjectMaterialStocks
            .FirstAsync(s => s.ProjectId == project.Id && s.MaterialId == material.Id);
        stock.QuantityAvailable = 30m;
        await db.SaveChangesAsync();

        // Deleting 100-unit purchase would yield -70 -> blocked.
        var blockedDelete = await inventory.DeletePurchaseAsync(created.EntityId!.Value, admin.Id);
        Assert.False(blockedDelete.Success);
        Assert.NotNull(await db.MaterialPurchases.FirstOrDefaultAsync(p => p.Id == created.EntityId));

        // Reducing quantity from 100 -> 60 would leave 30 - 100 + 60 = -10 -> blocked.
        var blockedEdit = await inventory.UpdatePurchaseAsync(
            created.EntityId!.Value,
            new PurchaseInput(project.Id, material.Id, null, "RoofCo", 60m, 8500m, DateTime.UtcNow.Date),
            admin.Id);
        Assert.False(blockedEdit.Success);

        // Editing quantity from 100 -> 120 leaves 30 - 100 + 120 = 50 -> succeeds.
        var validEdit = await inventory.UpdatePurchaseAsync(
            created.EntityId!.Value,
            new PurchaseInput(project.Id, material.Id, null, "RoofCo", 120m, 9000m, DateTime.UtcNow.Date),
            admin.Id);
        Assert.True(validEdit.Success);
        Assert.Equal(50m, (await db.ProjectMaterialStocks.AsNoTracking().FirstAsync(s => s.Id == stock.Id)).QuantityAvailable);

        // Add another 40 units and cleanly delete that second purchase.
        var second = await inventory.RecordPurchaseAsync(
            new PurchaseInput(project.Id, material.Id, null, "RoofCo", 40m, 9500m, DateTime.UtcNow.Date),
            admin.Id);
        Assert.True(second.Success);

        var deletedSecond = await inventory.DeletePurchaseAsync(second.EntityId!.Value, admin.Id);
        Assert.True(deletedSecond.Success);
        Assert.Null(await db.MaterialPurchases.FirstOrDefaultAsync(p => p.Id == second.EntityId));
        Assert.Equal(50m, (await db.ProjectMaterialStocks.AsNoTracking().FirstAsync(s => s.Id == stock.Id)).QuantityAvailable);
    }

    [Fact]
    public async Task MaterialPurchasesController_SiteManager_CannotCreatePurchaseForUnassignedProject()
    {
        await using var db = CreateContext(nameof(MaterialPurchasesController_SiteManager_CannotCreatePurchaseForUnassignedProject));
        await DbInitializer.SeedAsync(db);

        var manager1 = await db.Users.FirstAsync(u => u.Username == "jmugisha");
        var assignedProjectId = await db.ProjectManagers
            .Where(pm => pm.UserId == manager1.Id && pm.Status == "Active")
            .Select(pm => pm.ProjectId)
            .FirstAsync();
        var unassignedProject = await db.Projects.FirstAsync(p => p.Id != assignedProjectId);
        var material = await db.Materials.FirstAsync();

        var controller = new MaterialPurchasesController(
            db,
            new ProjectScopeService(db),
            new InventoryService(db, new AuditService(db)));

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, manager1.Id.ToString()),
                new Claim(ClaimTypes.Role, manager1.Role)
            }, "Cookies"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new StubTempDataProvider());

        var result = await controller.Create(new MaterialPurchaseFormViewModel
        {
            ProjectId = unassignedProject.Id,
            MaterialId = material.Id,
            SupplierName = "Unauthorized Vendor",
            Quantity = 10m,
            UnitPrice = 5000m,
            PurchaseDate = DateTime.UtcNow.Date
        });

        Assert.IsType<ForbidResult>(result);
    }
}
