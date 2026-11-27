using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SiteTrack.Controllers;
using SiteTrack.Data;
using SiteTrack.Security;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Tests;

public class PermissionAuthorizationTests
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
    public async Task DbInitializer_SeedsDefaultPermissionsPerRole()
    {
        await using var db = CreateContext(nameof(DbInitializer_SeedsDefaultPermissionsPerRole));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var manager = await db.Users.FirstAsync(u => u.Role == "SiteManager");

        var adminGranted = await db.UserPermissions
            .CountAsync(up => up.UserId == admin.Id && up.IsGranted);
        var managerGranted = await db.UserPermissions
            .CountAsync(up => up.UserId == manager.Id && up.IsGranted);
        var managerTotal = await db.UserPermissions
            .CountAsync(up => up.UserId == manager.Id);

        Assert.Equal(PermissionCatalog.All.Count, adminGranted);
        Assert.Equal(PermissionCatalog.GetDefaultsForRole("SiteManager").Count, managerGranted);
        Assert.Equal(PermissionCatalog.All.Count, managerTotal);
    }

    [Fact]
    public async Task PermissionPolicyProvider_ResolvesDynamicPermissionRequirement()
    {
        var provider = new PermissionPolicyProvider(Options.Create(new AuthorizationOptions()));
        var attr = new RequirePermissionAttribute(PermissionCatalog.CanExportReports);

        var policy = await provider.GetPolicyAsync(attr.Policy!);

        Assert.NotNull(policy);
        var req = Assert.Single(policy!.Requirements.OfType<PermissionRequirement>());
        Assert.Equal(PermissionCatalog.CanExportReports, req.PermissionKey);
    }

    [Fact]
    public async Task RevokingPermission_ImmediatelyFailsAuthorizationAndLogsAudit()
    {
        await using var db = CreateContext(nameof(RevokingPermission_ImmediatelyFailsAuthorizationAndLogsAudit));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var manager = await db.Users.FirstAsync(u => u.Role == "SiteManager");

        var audit = new AuditService(db);
        var permissionService = new PermissionService(db, audit);
        var handler = new PermissionAuthorizationHandler(permissionService);

        var managerPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, manager.Id.ToString()),
            new Claim(ClaimTypes.Role, manager.Role)
        }, "Cookies"));

        var requirement = new PermissionRequirement(PermissionCatalog.CanExportReports);

        // Initially SiteManager has CanExportReports granted by role default.
        var initialCtx = new AuthorizationHandlerContext(new[] { requirement }, managerPrincipal, null);
        await ((IAuthorizationHandler)handler).HandleAsync(initialCtx);
        Assert.True(initialCtx.HasSucceeded);

        // Admin revokes CanExportReports via PermissionsController.Manage POST.
        var controller = new PermissionsController(db, permissionService);
        var adminHttp = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                new Claim(ClaimTypes.Role, "Admin")
            }, "Cookies"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = adminHttp };
        controller.TempData = new TempDataDictionary(adminHttp, new StubTempDataProvider());

        var remaining = PermissionCatalog.GetDefaultsForRole("SiteManager")
            .Where(k => k != PermissionCatalog.CanExportReports)
            .ToList();

        var postResult = await controller.Manage(manager.Id, remaining);
        var redirect = Assert.IsType<RedirectToActionResult>(postResult);
        Assert.Equal("Manage", redirect.ActionName);

        // Revocation takes effect immediately on the next requirement check without re-login.
        var revokedCtx = new AuthorizationHandlerContext(new[] { requirement }, managerPrincipal, null);
        await ((IAuthorizationHandler)handler).HandleAsync(revokedCtx);
        Assert.False(revokedCtx.HasSucceeded);

        var auditLog = await db.AuditLogs
            .OrderByDescending(a => a.Id)
            .FirstOrDefaultAsync(a => a.Action == "UpdatePermissions" && a.EntityId == manager.Id);
        Assert.NotNull(auditLog);
        Assert.Equal("UserPermission", auditLog!.EntityName);
        Assert.Equal(admin.Id, auditLog.ActorUserId);
    }

    [Fact]
    public async Task UsersControllerCreate_SeedsDefaultPermissionsForNewSiteManager()
    {
        await using var db = CreateContext(nameof(UsersControllerCreate_SeedsDefaultPermissionsForNewSiteManager));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var audit = new AuditService(db);
        var permissionService = new PermissionService(db, audit);
        var controller = new UsersController(db, audit, permissionService);

        var adminHttp = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                new Claim(ClaimTypes.Role, "Admin")
            }, "Cookies"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = adminHttp };
        controller.TempData = new TempDataDictionary(adminHttp, new StubTempDataProvider());

        var result = await controller.Create(new UserCreateViewModel
        {
            FullName = "Jean Paul Habimana",
            Username = "jphabimana",
            Email = "jphabimana@auca.ac.rw",
            Role = "SiteManager",
            Status = "Active",
            Password = "Password@123",
            ConfirmPassword = "Password@123"
        });

        Assert.IsType<RedirectToActionResult>(result);

        var createdUser = await db.Users.FirstAsync(u => u.Username == "jphabimana");
        var seededPerms = await db.UserPermissions
            .Where(up => up.UserId == createdUser.Id)
            .ToListAsync();

        Assert.Equal(PermissionCatalog.All.Count, seededPerms.Count);
        Assert.Equal(
            PermissionCatalog.GetDefaultsForRole("SiteManager").Count,
            seededPerms.Count(up => up.IsGranted));
    }
}
