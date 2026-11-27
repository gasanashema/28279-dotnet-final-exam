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

public class MaterialTransferTests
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
    public async Task TransferMaterialAsync_UpdatesSourceAndDestinationStocksAtomically_WithPairedAuditMovements()
    {
        await using var db = CreateContext(nameof(TransferMaterialAsync_UpdatesSourceAndDestinationStocksAtomically_WithPairedAuditMovements));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var projects = await db.Projects.Take(2).ToListAsync();
        var sourceProject = projects[0];
        var destProject = projects[1];
        var category = await db.MaterialCategories.FirstAsync();

        var material = new Material
        {
            CategoryId = category.Id,
            MaterialName = "Transferable Scaffolding Tubes",
            Unit = "Pipe",
            CurrentPrice = 15000m,
            Status = "Active"
        };
        db.Materials.Add(material);
        await db.SaveChangesAsync();

        var inventory = new InventoryService(db, new AuditService(db));
        await inventory.RecordPurchaseAsync(
            new PurchaseInput(sourceProject.Id, material.Id, null, "MetalMart", 80m, 15000m, DateTime.UtcNow.Date),
            admin.Id);
        await inventory.RecordPurchaseAsync(
            new PurchaseInput(destProject.Id, material.Id, null, "MetalMart", 20m, 20000m, DateTime.UtcNow.Date),
            admin.Id);

        // Transfer 20 pipes @ 15,000 from source (80 -> 60) to dest (20 @ 20,000 -> 40 @ weighted 17,500)
        var result = await inventory.TransferMaterialAsync(
            new TransferInput(sourceProject.Id, destProject.Id, material.Id, 20m, DateTime.UtcNow.Date, "Shift to phase 2 tower"),
            admin.Id);

        Assert.True(result.Success);

        var sourceStock = await db.ProjectMaterialStocks.AsNoTracking()
            .FirstAsync(s => s.ProjectId == sourceProject.Id && s.MaterialId == material.Id);
        var destStock = await db.ProjectMaterialStocks.AsNoTracking()
            .FirstAsync(s => s.ProjectId == destProject.Id && s.MaterialId == material.Id);

        Assert.Equal(60m, sourceStock.QuantityAvailable);
        Assert.Equal(40m, destStock.QuantityAvailable);
        Assert.Equal(17500m, destStock.AverageUnitPrice);

        var transferOut = await db.MaterialStockMovements
            .FirstOrDefaultAsync(m => m.ReferenceType == "transfer" && m.ReferenceId == result.EntityId && m.MovementType == "TRANSFER_OUT");
        var transferIn = await db.MaterialStockMovements
            .FirstOrDefaultAsync(m => m.ReferenceType == "transfer" && m.ReferenceId == result.EntityId && m.MovementType == "TRANSFER_IN");

        Assert.NotNull(transferOut);
        Assert.NotNull(transferIn);
        Assert.Equal(sourceProject.Id, transferOut!.ProjectId);
        Assert.Equal(destProject.Id, transferIn!.ProjectId);
        Assert.Equal(20m, transferOut.Quantity);
        Assert.Equal(20m, transferIn.Quantity);
    }

    [Fact]
    public async Task TransferMaterialAsync_RejectsSameProjectAndInsufficientSourceStock()
    {
        await using var db = CreateContext(nameof(TransferMaterialAsync_RejectsSameProjectAndInsufficientSourceStock));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var projects = await db.Projects.Take(2).ToListAsync();
        var stock = await db.ProjectMaterialStocks.FirstAsync(s => s.ProjectId == projects[0].Id && s.QuantityAvailable > 0m);
        var initialQty = stock.QuantityAvailable;

        var inventory = new InventoryService(db, new AuditService(db));

        var sameProject = await inventory.TransferMaterialAsync(
            new TransferInput(projects[0].Id, projects[0].Id, stock.MaterialId, 5m, DateTime.UtcNow.Date, null),
            admin.Id);
        Assert.False(sameProject.Success);

        var insufficient = await inventory.TransferMaterialAsync(
            new TransferInput(projects[0].Id, projects[1].Id, stock.MaterialId, initialQty + 50m, DateTime.UtcNow.Date, null),
            admin.Id);
        Assert.False(insufficient.Success);

        Assert.Equal(initialQty, (await db.ProjectMaterialStocks.AsNoTracking().FirstAsync(s => s.Id == stock.Id)).QuantityAvailable);
    }

    [Fact]
    public async Task MaterialTransfersController_RejectsUnassignedSourceProject()
    {
        await using var db = CreateContext(nameof(MaterialTransfersController_RejectsUnassignedSourceProject));
        await DbInitializer.SeedAsync(db);

        var manager1 = await db.Users.FirstAsync(u => u.Username == "jmugisha");
        var assignedProjectId = await db.ProjectManagers
            .Where(pm => pm.UserId == manager1.Id && pm.Status == "Active")
            .Select(pm => pm.ProjectId)
            .FirstAsync();
        var otherProject = await db.Projects.FirstAsync(p => p.Id != assignedProjectId);
        var material = await db.Materials.FirstAsync();

        var controller = new MaterialTransfersController(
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

        var result = await controller.Create(new MaterialTransferFormViewModel
        {
            SourceProjectId = otherProject.Id,
            DestinationProjectId = assignedProjectId,
            MaterialId = material.Id,
            Quantity = 5m,
            TransferDate = DateTime.UtcNow.Date
        });

        Assert.IsType<ForbidResult>(result);
    }
}
