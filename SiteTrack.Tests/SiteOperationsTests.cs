using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using SiteTrack.Controllers;
using SiteTrack.Data;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Tests;

public class SiteOperationsTests
{
    private static SiteTrackDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<SiteTrackDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new SiteTrackDbContext(options);
    }

    private sealed class StubEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "SiteTrack";
        public IFileProvider WebRootFileProvider { get; set; } = null!;
        public string WebRootPath { get; set; } = string.Empty;
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static IFormFile CreateFormFile(string fileName, byte[] content)
        => new FormFile(new MemoryStream(content), 0, content.Length, "Photos", fileName);

    [Theory]
    [InlineData(-1, false)]
    [InlineData(101, false)]
    [InlineData(0, true)]
    [InlineData(65, true)]
    [InlineData(100, true)]
    public void ProjectActivityFormViewModel_ProgressPercentage_EnforcesZeroToHundred(int progress, bool expectedValid)
    {
        var vm = new ProjectActivityFormViewModel
        {
            ProjectId = 1,
            ActivityTitle = "Column Concrete Pour",
            ActivityDate = DateTime.UtcNow.Date,
            ProgressPercentage = progress
        };

        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(vm, new ValidationContext(vm), results, validateAllProperties: true);

        Assert.Equal(expectedValid, valid);
    }

    [Fact]
    public async Task DailySiteReportsController_ValidatesPhotoExtensionsAndSize_AndStoresMultiPhotoGallery()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"st_reports_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);

        try
        {
            await using var db = CreateContext(nameof(DailySiteReportsController_ValidatesPhotoExtensionsAndSize_AndStoresMultiPhotoGallery));
            await DbInitializer.SeedAsync(db);

            var manager = await db.Users.FirstAsync(u => u.Username == "jmugisha");
            var assignedProjectId = await db.ProjectManagers
                .Where(pm => pm.UserId == manager.Id && pm.Status == "Active")
                .Select(pm => pm.ProjectId)
                .FirstAsync();

            var env = new StubEnvironment { ContentRootPath = tempRoot, WebRootPath = tempRoot };
            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, manager.Id.ToString()),
                    new Claim(ClaimTypes.Role, manager.Role)
                }, "Cookies"))
            };
            var tempData = new TempDataDictionary(httpContext, new StubTempDataProvider());

            // 1. PDF/non-image file rejected on Daily Site Report (images only).
            var invalidCtrl = new DailySiteReportsController(
                db,
                new ProjectScopeService(db),
                new FileUploadService(env),
                new AuditService(db))
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                TempData = tempData
            };

            var rejected = await invalidCtrl.Create(new DailySiteReportFormViewModel
            {
                ProjectId = assignedProjectId,
                ReportDate = DateTime.UtcNow.Date,
                WorkCompleted = "Roof truss alignment",
                WorkersPresentCount = 12,
                Photos = new List<IFormFile> { CreateFormFile("invoice.pdf", Encoding.UTF8.GetBytes("%PDF")) }
            });
            Assert.IsType<ViewResult>(rejected);
            Assert.False(invalidCtrl.ModelState.IsValid);

            // 2. Oversized image (>5 MB) rejected.
            var oversizedCtrl = new DailySiteReportsController(
                db,
                new ProjectScopeService(db),
                new FileUploadService(env),
                new AuditService(db))
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                TempData = tempData
            };
            var tooBig = await oversizedCtrl.Create(new DailySiteReportFormViewModel
            {
                ProjectId = assignedProjectId,
                ReportDate = DateTime.UtcNow.Date,
                WorkCompleted = "Roof truss alignment",
                WorkersPresentCount = 12,
                Photos = new List<IFormFile> { CreateFormFile("huge.jpg", new byte[FileUploadService.MaxFileSizeBytes + 512]) }
            });
            Assert.IsType<ViewResult>(tooBig);
            Assert.False(oversizedCtrl.ModelState.IsValid);

            // 3. Valid multi-photo report saves report + photos under /uploads/reports/.
            var validCtrl = new DailySiteReportsController(
                db,
                new ProjectScopeService(db),
                new FileUploadService(env),
                new AuditService(db))
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                TempData = tempData
            };
            var createdResult = await validCtrl.Create(new DailySiteReportFormViewModel
            {
                ProjectId = assignedProjectId,
                ReportDate = DateTime.UtcNow.Date,
                WorkCompleted = "Completed 3rd slab rebar cage & concrete curing",
                WorkersPresentCount = 18,
                MaterialsConsumedSummary = "40 bags cement",
                PhotoCaption = "Zone C progress",
                Photos = new List<IFormFile>
                {
                    CreateFormFile("site1.jpg", Encoding.UTF8.GetBytes("jpeg1")),
                    CreateFormFile("site2.png", Encoding.UTF8.GetBytes("png2"))
                }
            });

            var redirect = Assert.IsType<RedirectToActionResult>(createdResult);
            Assert.Equal("Details", redirect.ActionName);

            var reportId = Assert.IsType<int>(redirect.RouteValues!["id"]);
            var savedPhotos = await db.DailySiteReportPhotos
                .Where(p => p.DailySiteReportId == reportId)
                .ToListAsync();
            Assert.Equal(2, savedPhotos.Count);
            Assert.All(savedPhotos, p => Assert.StartsWith("/uploads/reports/", p.FilePath));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task ProjectActivitiesAndReports_SiteManager_CannotAccessUnassignedProject()
    {
        await using var db = CreateContext(nameof(ProjectActivitiesAndReports_SiteManager_CannotAccessUnassignedProject));
        await DbInitializer.SeedAsync(db);

        var manager = await db.Users.FirstAsync(u => u.Username == "jmugisha");
        var assignedProjectId = await db.ProjectManagers
            .Where(pm => pm.UserId == manager.Id && pm.Status == "Active")
            .Select(pm => pm.ProjectId)
            .FirstAsync();
        var otherProject = await db.Projects.FirstAsync(p => p.Id != assignedProjectId);

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, manager.Id.ToString()),
                new Claim(ClaimTypes.Role, manager.Role)
            }, "Cookies"))
        };
        var tempData = new TempDataDictionary(httpContext, new StubTempDataProvider());
        var scope = new ProjectScopeService(db);
        var audit = new AuditService(db);

        var actCtrl = new ProjectActivitiesController(db, scope, audit)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = tempData
        };
        var repCtrl = new DailySiteReportsController(db, scope, new FileUploadService(new StubEnvironment()), audit)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = tempData
        };

        Assert.IsType<ForbidResult>(await actCtrl.Create(new ProjectActivityFormViewModel
        {
            ProjectId = otherProject.Id,
            ActivityTitle = "Unauthorized site log",
            ProgressPercentage = 20,
            ActivityDate = DateTime.UtcNow.Date
        }));

        Assert.IsType<ForbidResult>(await repCtrl.Create(new DailySiteReportFormViewModel
        {
            ProjectId = otherProject.Id,
            WorkCompleted = "Unauthorized site report",
            WorkersPresentCount = 5,
            ReportDate = DateTime.UtcNow.Date
        }));
    }
}
