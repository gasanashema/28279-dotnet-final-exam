using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Controllers;
using SiteTrack.Data;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Tests;

public class UsersAndAuditTests
{
    private static SiteTrackDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<SiteTrackDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new SiteTrackDbContext(options);
    }

    private static UsersController CreateUsersController(SiteTrackDbContext db, int adminId)
    {
        var audit = new AuditService(db);
        var controller = new UsersController(db, audit);
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, adminId.ToString()),
                new Claim(ClaimTypes.Role, "Admin")
            }, "Cookies"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new StubTempDataProvider());
        return controller;
    }

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    [Fact]
    public void UsersAndAuditLogsControllers_RequireAdminRole()
    {
        var usersAttr = typeof(UsersController).GetCustomAttribute<AuthorizeAttribute>();
        var auditAttr = typeof(AuditLogsController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(usersAttr);
        Assert.Equal("Admin", usersAttr!.Roles);
        Assert.NotNull(auditAttr);
        Assert.Equal("Admin", auditAttr!.Roles);
    }

    [Fact]
    public async Task Create_DuplicateUsernameOrEmail_ReturnsValidationErrorsWithoutSaving()
    {
        await using var db = CreateContext(nameof(Create_DuplicateUsernameOrEmail_ReturnsValidationErrorsWithoutSaving));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var controller = CreateUsersController(db, admin.Id);

        var result = await controller.Create(new UserCreateViewModel
        {
            FullName = "Duplicate Test",
            Username = "admin",
            Email = admin.Email,
            Role = "SiteManager",
            Status = "Active",
            Password = "Password@123",
            ConfirmPassword = "Password@123"
        });

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey("Username"));
        Assert.True(controller.ModelState.ContainsKey("Email"));
        Assert.Equal(3, await db.Users.CountAsync());
    }

    [Fact]
    public async Task SoftDeleteUser_HidesFromIndexBlocksLoginAndWritesAuditLog()
    {
        await using var db = CreateContext(nameof(SoftDeleteUser_HidesFromIndexBlocksLoginAndWritesAuditLog));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var target = await db.Users.FirstAsync(u => u.Username == "auwimana");
        var controller = CreateUsersController(db, admin.Id);

        await controller.DeleteConfirmed(target.Id);

        var indexResult = await controller.Index(null, null, null) as ViewResult;
        var vm = Assert.IsType<UsersIndexViewModel>(indexResult?.Model);
        Assert.DoesNotContain(vm.Users, u => u.Id == target.Id);

        var raw = await db.Users.IgnoreQueryFilters().FirstAsync(u => u.Id == target.Id);
        Assert.True(raw.IsDeleted);
        Assert.Equal("Inactive", raw.Status);

        var auth = new AuthService(db, new NotificationService(db, new MailKitEmailService(
            Microsoft.Extensions.Options.Options.Create(new SmtpOptions()),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<MailKitEmailService>.Instance)));
        var loginAttempt = await auth.ValidateCredentialsAndSendOtpAsync("auwimana", "Manager@123");
        Assert.False(loginAttempt.Success);

        var auditLogs = await new AuditService(db).QueryAsync(entityName: "User");
        Assert.Contains(auditLogs, l => l.Action == "SoftDelete" && l.EntityId == target.Id);
    }

    [Fact]
    public async Task SelfDeleteAndSelfDeactivate_AreBlocked()
    {
        await using var db = CreateContext(nameof(SelfDeleteAndSelfDeactivate_AreBlocked));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var controller = CreateUsersController(db, admin.Id);

        await controller.ToggleStatus(admin.Id);
        await controller.DeleteConfirmed(admin.Id);

        var refreshed = await db.Users.FirstAsync(u => u.Id == admin.Id);
        Assert.Equal("Active", refreshed.Status);
        Assert.False(refreshed.IsDeleted);
    }
}
