using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Controllers;
using SiteTrack.Data;
using SiteTrack.Models;
using SiteTrack.Services;

namespace SiteTrack.Tests;

public class WorkerPaymentsTests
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
    public async Task RecordPaymentAsync_RejectsMissingAbsentOrDuplicateAttendance_AndOverPayment()
    {
        await using var db = CreateContext(nameof(RecordPaymentAsync_RejectsMissingAbsentOrDuplicateAttendance_AndOverPayment));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var project = await db.Projects.FirstAsync();
        var worker = await db.SiteWorkers.FirstAsync(w => w.Status == "Active");
        var labor = new LaborService(db, new AuditService(db));

        // 1. Missing attendance -> rejected.
        var missing = await labor.RecordPaymentAsync(new PaymentCreateInput(99999, 5000m, "Paid", null), admin.Id);
        Assert.False(missing.Success);

        // 2. Absent attendance -> rejected.
        var absentAtt = await labor.RecordAttendanceAsync(
            new AttendanceInput(project.Id, worker.Id, DateTime.UtcNow.Date.AddDays(3), "Absent", "Did not report"),
            admin.Id);
        Assert.True(absentAtt.Success);

        var absentPay = await labor.RecordPaymentAsync(new PaymentCreateInput(absentAtt.EntityId!.Value, null, "Pending", null), admin.Id);
        Assert.False(absentPay.Success);

        // 3. Present attendance -> over-payment (> AmountOwed) rejected cleanly.
        var presentAtt = await labor.RecordAttendanceAsync(
            new AttendanceInput(project.Id, worker.Id, DateTime.UtcNow.Date.AddDays(4), "Present", "Concrete pour"),
            admin.Id);
        Assert.True(presentAtt.Success);

        var overPay = await labor.RecordPaymentAsync(
            new PaymentCreateInput(presentAtt.EntityId!.Value, worker.DailyRate + 1000m, "Paid", null),
            admin.Id);
        Assert.False(overPay.Success);

        // 4. Valid 1:1 Present payment succeeds -> pre-fills DailyRate/AmountOwed; duplicate rejected.
        var validPay = await labor.RecordPaymentAsync(
            new PaymentCreateInput(presentAtt.EntityId!.Value, 0m, "Pending", "Approved pending"),
            admin.Id);
        Assert.True(validPay.Success);

        var created = await db.WorkerPayments.AsNoTracking().FirstAsync(p => p.Id == validPay.EntityId);
        Assert.Equal(worker.DailyRate, created.DailyRate);
        Assert.Equal(worker.DailyRate, created.AmountOwed);
        Assert.Equal("Pending", created.PaymentStatus);

        var duplicatePay = await labor.RecordPaymentAsync(
            new PaymentCreateInput(presentAtt.EntityId!.Value, null, "Paid", null),
            admin.Id);
        Assert.False(duplicatePay.Success);
    }

    [Fact]
    public async Task BatchSettle_UpdatesPendingPaymentsToPaidWithPaidByIdAndAmountPaid()
    {
        await using var db = CreateContext(nameof(BatchSettle_UpdatesPendingPaymentsToPaidWithPaidByIdAndAmountPaid));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var project = await db.Projects.FirstAsync();
        var workers = await db.SiteWorkers.Where(w => w.Status == "Active").Take(2).ToListAsync();
        var labor = new LaborService(db, new AuditService(db));
        var date = DateTime.UtcNow.Date.AddDays(6);

        var payIds = new List<int>();
        foreach (var w in workers)
        {
            var att = await labor.RecordAttendanceAsync(new AttendanceInput(project.Id, w.Id, date, "Present", "Site work"), admin.Id);
            Assert.True(att.Success);
            var pay = await labor.RecordPaymentAsync(new PaymentCreateInput(att.EntityId!.Value, 0m, "Pending", null), admin.Id);
            Assert.True(pay.Success);
            payIds.Add(pay.EntityId!.Value);
        }

        var controller = new WorkerPaymentsController(db, new ProjectScopeService(db), labor);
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

        var redirect = Assert.IsType<RedirectToActionResult>(await controller.BatchSettle(payIds));
        Assert.Equal("Index", redirect.ActionName);

        var settled = await db.WorkerPayments.AsNoTracking().Where(p => payIds.Contains(p.Id)).ToListAsync();
        Assert.Equal(2, settled.Count);
        Assert.All(settled, p =>
        {
            Assert.Equal("Paid", p.PaymentStatus);
            Assert.Equal(p.AmountOwed, p.AmountPaid);
            Assert.Equal(admin.Id, p.PaidById);
        });
    }
}
