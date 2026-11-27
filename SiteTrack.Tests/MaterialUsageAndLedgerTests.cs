using System.Reflection;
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

public class MaterialUsageAndLedgerTests
{
    private static SiteTrackDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<SiteTrackDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new SiteTrackDbContext(options);
    }

    private sealed class StubEmailService : IEmailService
    {
        public Task<EmailSendResult> SendEmailAsync(
            string toEmail,
            string subject,
            string htmlBody,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new EmailSendResult(true, null));
    }

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    [Fact]
    public void StockMovementsController_IsStrictlyReadOnly_HasNoCreateEditOrDeleteActions()
    {
        var postMethods = typeof(StockMovementsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttribute<HttpPostAttribute>() != null ||
                        m.Name.Contains("Create", StringComparison.OrdinalIgnoreCase) ||
                        m.Name.Contains("Edit", StringComparison.OrdinalIgnoreCase) ||
                        m.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Empty(postMethods);
    }

    [Fact]
    public async Task RecordUsageAsync_ExceedingAvailableStock_IsRejectedWithoutDeducting()
    {
        await using var db = CreateContext(nameof(RecordUsageAsync_ExceedingAvailableStock_IsRejectedWithoutDeducting));
        await DbInitializer.SeedAsync(db);

        var manager = await db.Users.FirstAsync(u => u.Username == "jmugisha");
        var assignedProjectId = await db.ProjectManagers
            .Where(pm => pm.UserId == manager.Id && pm.Status == "Active")
            .Select(pm => pm.ProjectId)
            .FirstAsync();

        var stock = await db.ProjectMaterialStocks
            .FirstAsync(s => s.ProjectId == assignedProjectId && s.QuantityAvailable > 0m);
        var beforeQty = stock.QuantityAvailable;

        var inventory = new InventoryService(db, new AuditService(db));
        var overUseResult = await inventory.RecordUsageAsync(
            new UsageInput(assignedProjectId, stock.MaterialId, beforeQty + 25m, DateTime.UtcNow.Date, "Over-request"),
            manager.Id);

        Assert.False(overUseResult.Success);
        Assert.Equal(beforeQty, (await db.ProjectMaterialStocks.AsNoTracking().FirstAsync(s => s.Id == stock.Id)).QuantityAvailable);
    }

    [Fact]
    public async Task RecordUpdateAndDeleteUsageAsync_DeductAtAvgPriceTriggerAlertAndRestoreOnDelete()
    {
        await using var db = CreateContext(nameof(RecordUpdateAndDeleteUsageAsync_DeductAtAvgPriceTriggerAlertAndRestoreOnDelete));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var stock = await db.ProjectMaterialStocks.FirstAsync(s => s.QuantityAvailable >= 30m);
        stock.MinimumQuantity = stock.QuantityAvailable - 10m;
        await db.SaveChangesAsync();

        var initialQty = stock.QuantityAvailable;
        var inventory = new InventoryService(db, new AuditService(db), new NotificationService(db, new StubEmailService()));

        // Use 20 units -> drops stock below MinimumQuantity -> logs OUT + LowStock notification.
        var created = await inventory.RecordUsageAsync(
            new UsageInput(stock.ProjectId, stock.MaterialId, 20m, DateTime.UtcNow.Date, "Foundation footing pour"),
            admin.Id);
        Assert.True(created.Success);

        var stockAfterUse = await db.ProjectMaterialStocks.AsNoTracking().FirstAsync(s => s.Id == stock.Id);
        Assert.Equal(initialQty - 20m, stockAfterUse.QuantityAvailable);

        var outMove = await db.MaterialStockMovements
            .FirstOrDefaultAsync(m => m.ReferenceType == "usage" && m.ReferenceId == created.EntityId && m.MovementType == "OUT");
        Assert.NotNull(outMove);
        Assert.Equal(stock.AverageUnitPrice, outMove!.UnitPrice);
        Assert.True(await db.NotificationLogs.AnyAsync(n => n.EventType == "LowStock" && n.UserId == admin.Id));

        // Update usage from 20 -> 15 -> restores +5 back to stock.
        var updated = await inventory.UpdateUsageAsync(
            created.EntityId!.Value,
            new UsageInput(stock.ProjectId, stock.MaterialId, 15m, DateTime.UtcNow.Date, "Revised footing pour"),
            admin.Id);
        Assert.True(updated.Success);
        Assert.Equal(initialQty - 15m, (await db.ProjectMaterialStocks.AsNoTracking().FirstAsync(s => s.Id == stock.Id)).QuantityAvailable);

        // Delete usage -> restores remaining 15 back to initialQty.
        var deleted = await inventory.DeleteUsageAsync(created.EntityId!.Value, admin.Id);
        Assert.True(deleted.Success);
        Assert.Null(await db.MaterialUsages.FirstOrDefaultAsync(u => u.Id == created.EntityId));
        Assert.Equal(initialQty, (await db.ProjectMaterialStocks.AsNoTracking().FirstAsync(s => s.Id == stock.Id)).QuantityAvailable);
    }

    [Fact]
    public async Task SiteManager_CannotAccessOrFilterUnassignedProjectInUsageOrLedger()
    {
        await using var db = CreateContext(nameof(SiteManager_CannotAccessOrFilterUnassignedProjectInUsageOrLedger));
        await DbInitializer.SeedAsync(db);

        var manager1 = await db.Users.FirstAsync(u => u.Username == "jmugisha");
        var assignedProjectId = await db.ProjectManagers
            .Where(pm => pm.UserId == manager1.Id && pm.Status == "Active")
            .Select(pm => pm.ProjectId)
            .FirstAsync();
        var otherProject = await db.Projects.FirstAsync(p => p.Id != assignedProjectId);

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, manager1.Id.ToString()),
                new Claim(ClaimTypes.Role, manager1.Role)
            }, "Cookies"))
        };
        var tempData = new TempDataDictionary(httpContext, new StubTempDataProvider());
        var scope = new ProjectScopeService(db);

        var usageCtrl = new MaterialUsageController(db, scope, new InventoryService(db, new AuditService(db)))
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = tempData
        };
        var ledgerCtrl = new StockMovementsController(db, scope)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = tempData
        };

        Assert.IsType<ForbidResult>(await usageCtrl.Index(otherProject.Id, null, null, null));
        Assert.IsType<ForbidResult>(await ledgerCtrl.Index(otherProject.Id, null, null, null, null, null));

        var allowedLedger = Assert.IsType<ViewResult>(await ledgerCtrl.Index(null, null, null, null, null, null));
        var ledgerVm = Assert.IsType<StockMovementsIndexViewModel>(allowedLedger.Model);
        Assert.All(ledgerVm.Movements, m => Assert.Equal(assignedProjectId, m.ProjectId));
    }
}
