using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Controllers;
using SiteTrack.Data;
using SiteTrack.ViewModels;

namespace SiteTrack.Tests;

public class DashboardControllerTests
{
    private static SiteTrackDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<SiteTrackDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new SiteTrackDbContext(options);
    }

    private static DashboardController CreateControllerWithUser(SiteTrackDbContext db, int userId, string fullName, string role)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, fullName),
            new Claim(ClaimTypes.Role, role)
        }, "Cookies");

        return new DashboardController(db)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    [Fact]
    public async Task Index_AdminSeesAllSeededProjectsAndTotals()
    {
        await using var db = CreateContext(nameof(Index_AdminSeesAllSeededProjectsAndTotals));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var controller = CreateControllerWithUser(db, admin.Id, admin.FullName, "Admin");

        var result = await controller.Index() as ViewResult;
        var vm = Assert.IsType<DashboardViewModel>(result?.Model);

        Assert.True(vm.IsAdmin);
        Assert.Equal(2, vm.TotalProjectsCount);
        Assert.Equal(1, vm.LowStockItemsCount);
        Assert.Equal(1, vm.PendingPaymentsCount);
    }

    [Fact]
    public async Task Index_SiteManagerSeesOnlyAssignedProject()
    {
        await using var db = CreateContext(nameof(Index_SiteManagerSeesOnlyAssignedProject));
        await DbInitializer.SeedAsync(db);
        var manager = await db.Users.FirstAsync(u => u.Username == "jmugisha");
        var controller = CreateControllerWithUser(db, manager.Id, manager.FullName, "SiteManager");

        var result = await controller.Index() as ViewResult;
        var vm = Assert.IsType<DashboardViewModel>(result?.Model);

        Assert.False(vm.IsAdmin);
        Assert.Equal(1, vm.TotalProjectsCount);
        Assert.Single(vm.Projects);
        Assert.Equal("Kigali Heights Commercial Annex", vm.Projects[0].ProjectName);
    }
}
