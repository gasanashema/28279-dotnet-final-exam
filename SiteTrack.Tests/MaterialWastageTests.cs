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

public class MaterialWastageTests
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

    private static IFormFile CreateFormFile(string fileName, byte[] content)
    {
        var stream = new MemoryStream(content);
        return new FormFile(stream, 0, content.Length, "EvidenceFile", fileName);
    }

    [Fact]
    public async Task FileUploadService_RejectsInvalidExtensionAndOversizedFiles_SavesValidEvidence()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"st_upload_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);

        try
        {
            var env = new StubEnvironment { ContentRootPath = tempRoot, WebRootPath = tempRoot };
            var service = new FileUploadService(env);

            var badExt = await service.SaveEvidenceFileAsync(
                CreateFormFile("script.exe", Encoding.UTF8.GetBytes("bad")),
                "wastage");
            Assert.False(badExt.Success);

            var hugeBytes = new byte[FileUploadService.MaxFileSizeBytes + 1024];
            var tooBig = await service.SaveEvidenceFileAsync(
                CreateFormFile("photo.jpg", hugeBytes),
                "wastage");
            Assert.False(tooBig.Success);

            var validPdf = await service.SaveEvidenceFileAsync(
                CreateFormFile("report.PDF", Encoding.UTF8.GetBytes("%PDF-1.4 sample")),
                "wastage");
            Assert.True(validPdf.Success);
            Assert.NotNull(validPdf.RelativePath);
            Assert.StartsWith("/uploads/wastage/", validPdf.RelativePath);
            Assert.EndsWith(".pdf", validPdf.RelativePath);

            var savedPhysical = Path.Combine(tempRoot, validPdf.RelativePath!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(savedPhysical));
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
    public async Task RecordAndDeleteWastageAsync_EnforcesAvailableStockWritesLedgerAndRestoresOnDelete()
    {
        await using var db = CreateContext(nameof(RecordAndDeleteWastageAsync_EnforcesAvailableStockWritesLedgerAndRestoresOnDelete));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var stock = await db.ProjectMaterialStocks.FirstAsync(s => s.QuantityAvailable >= 20m);
        stock.MinimumQuantity = stock.QuantityAvailable - 5m;
        await db.SaveChangesAsync();

        var initialQty = stock.QuantityAvailable;
        var inventory = new InventoryService(db, new AuditService(db), new NotificationService(db, new StubEmailService()));

        var overStock = await inventory.RecordWastageAsync(
            new WastageInput(stock.ProjectId, stock.MaterialId, initialQty + 10m, DateTime.UtcNow.Date, "Over-request", null),
            admin.Id);
        Assert.False(overStock.Success);

        var valid = await inventory.RecordWastageAsync(
            new WastageInput(stock.ProjectId, stock.MaterialId, 10m, DateTime.UtcNow.Date, "Water damage", "/uploads/wastage/sample.jpg"),
            admin.Id);
        Assert.True(valid.Success);

        Assert.Equal(initialQty - 10m, (await db.ProjectMaterialStocks.AsNoTracking().FirstAsync(s => s.Id == stock.Id)).QuantityAvailable);
        Assert.True(await db.MaterialStockMovements.AnyAsync(m =>
            m.ReferenceType == "wastage" &&
            m.ReferenceId == valid.EntityId &&
            m.MovementType == "WASTAGE"));

        var deleted = await inventory.DeleteWastageAsync(valid.EntityId!.Value, admin.Id);
        Assert.True(deleted.Success);
        Assert.Null(await db.MaterialWastages.FirstOrDefaultAsync(w => w.Id == valid.EntityId));
        Assert.Equal(initialQty, (await db.ProjectMaterialStocks.AsNoTracking().FirstAsync(s => s.Id == stock.Id)).QuantityAvailable);
    }

    [Fact]
    public async Task MaterialWastageController_RejectsUnassignedSiteAndSavesUploadedEvidencePath()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"st_ctrl_upload_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);

        try
        {
            await using var db = CreateContext(nameof(MaterialWastageController_RejectsUnassignedSiteAndSavesUploadedEvidencePath));
            await DbInitializer.SeedAsync(db);

            var manager1 = await db.Users.FirstAsync(u => u.Username == "jmugisha");
            var assignedProjectId = await db.ProjectManagers
                .Where(pm => pm.UserId == manager1.Id && pm.Status == "Active")
                .Select(pm => pm.ProjectId)
                .FirstAsync();
            var otherProject = await db.Projects.FirstAsync(p => p.Id != assignedProjectId);
            var stock = await db.ProjectMaterialStocks.FirstAsync(s => s.ProjectId == assignedProjectId && s.QuantityAvailable >= 5m);

            var env = new StubEnvironment { ContentRootPath = tempRoot, WebRootPath = tempRoot };
            var controller = new MaterialWastageController(
                db,
                new ProjectScopeService(db),
                new InventoryService(db, new AuditService(db)),
                new FileUploadService(env));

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

            var forbidden = await controller.Create(new MaterialWastageFormViewModel
            {
                ProjectId = otherProject.Id,
                MaterialId = stock.MaterialId,
                QuantityWasted = 2m,
                Reason = "Unauthorized site",
                WastageDate = DateTime.UtcNow.Date
            });
            Assert.IsType<ForbidResult>(forbidden);

            var validPost = await controller.Create(new MaterialWastageFormViewModel
            {
                ProjectId = assignedProjectId,
                MaterialId = stock.MaterialId,
                QuantityWasted = 2m,
                Reason = "Broken during unloading",
                WastageDate = DateTime.UtcNow.Date,
                EvidenceFile = CreateFormFile("damage.jpg", Encoding.UTF8.GetBytes("fake-jpeg-bytes"))
            });
            var redirect = Assert.IsType<RedirectToActionResult>(validPost);
            Assert.Equal("Details", redirect.ActionName);

            var saved = await db.MaterialWastages.OrderByDescending(w => w.Id).FirstAsync();
            Assert.NotNull(saved.EvidenceFilePath);
            Assert.StartsWith("/uploads/wastage/", saved.EvidenceFilePath);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }
}
