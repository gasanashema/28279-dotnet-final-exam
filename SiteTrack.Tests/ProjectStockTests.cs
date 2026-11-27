using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Controllers;
using SiteTrack.Data;
using SiteTrack.Security;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Tests;

public class ProjectStockTests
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
    public void AdjustStockActions_RequireCanAdjustStockPermission()
    {
        var getAttr = typeof(ProjectStockController)
            .GetMethod(nameof(ProjectStockController.AdjustStock), new[] { typeof(int) })!
            .GetCustomAttribute<RequirePermissionAttribute>();
        var postAttr = typeof(ProjectStockController)
            .GetMethod(nameof(ProjectStockController.AdjustStock), new[] { typeof(int), typeof(AdjustStockViewModel) })!
            .GetCustomAttribute<RequirePermissionAttribute>();

        Assert.NotNull(getAttr);
        Assert.Equal($"{RequirePermissionAttribute.PolicyPrefix}{PermissionCatalog.CanAdjustStock}", getAttr!.Policy);
        Assert.NotNull(postAttr);
        Assert.Equal($"{RequirePermissionAttribute.PolicyPrefix}{PermissionCatalog.CanAdjustStock}", postAttr!.Policy);
    }

    [Fact]
    public async Task AdjustStockAsync_BelowZeroIsBlocked_LowStockTriggersAdjustmentAndAdminNotifications()
    {
        await using var db = CreateContext(nameof(AdjustStockAsync_BelowZeroIsBlocked_LowStockTriggersAdjustmentAndAdminNotifications));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var stock = await db.ProjectMaterialStocks.FirstAsync(s => s.QuantityAvailable >= 20m);
        stock.MinimumQuantity = 25m;
        await db.SaveChangesAsync();

        var audit = new AuditService(db);
        var notification = new NotificationService(db, new StubEmailService());
        var inventory = new InventoryService(db, audit, notification);

        // Attempt adjustment that drives stock below zero.
        var blocked = await inventory.AdjustStockAsync(stock.Id, -(stock.QuantityAvailable + 5m), "Over-deduction test", admin.Id);
        Assert.False(blocked.Success);

        var beforeAlertCount = await db.NotificationLogs.CountAsync(n => n.EventType == "LowStock" && n.UserId == admin.Id);

        // Deduct down to 10 (< MinimumQuantity 25) -> triggers ADJUSTMENT + LowStock notifications.
        var delta = -(stock.QuantityAvailable - 10m);
        var adjusted = await inventory.AdjustStockAsync(stock.Id, delta, "Physical yard count shrinkage", admin.Id);
        Assert.True(adjusted.Success);

        var updatedStock = await db.ProjectMaterialStocks.AsNoTracking().FirstAsync(s => s.Id == stock.Id);
        Assert.Equal(10m, updatedStock.QuantityAvailable);

        var movement = await db.MaterialStockMovements
            .OrderByDescending(m => m.Id)
            .FirstAsync(m => m.ReferenceType == "stock_adjustment" && m.ReferenceId == stock.Id);
        Assert.Equal("ADJUSTMENT", movement.MovementType);
        Assert.Equal(delta, movement.Quantity);
        Assert.Equal("Physical yard count shrinkage", movement.Description);

        var afterAlertCount = await db.NotificationLogs.CountAsync(n => n.EventType == "LowStock" && n.UserId == admin.Id);
        Assert.True(afterAlertCount > beforeAlertCount);
    }

    [Fact]
    public async Task ProjectStockController_NeedsReorderFilter_ShowsOnlyBelowMinimumItemsInScope()
    {
        await using var db = CreateContext(nameof(ProjectStockController_NeedsReorderFilter_ShowsOnlyBelowMinimumItemsInScope));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var audit = new AuditService(db);
        var inventory = new InventoryService(db, audit);

        var controller = new ProjectStockController(
            db,
            new ProjectScopeService(db),
            inventory,
            new PermissionService(db, audit));

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                new Claim(ClaimTypes.Role, "Admin")
            }, "Cookies"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new StubTempDataProvider());

        var result = Assert.IsType<ViewResult>(await controller.Index(null, needsReorder: true, search: null));
        var vm = Assert.IsType<ProjectStockIndexViewModel>(result.Model);

        Assert.NotEmpty(vm.Items);
        Assert.All(vm.Items, item => Assert.True(item.QuantityAvailable < item.MinimumQuantity));
    }
}
