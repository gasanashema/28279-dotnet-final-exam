using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SiteTrack.Data;
using SiteTrack.Services;

namespace SiteTrack.Tests;

public class NotificationServiceTests
{
    private sealed class FakeEmailService : IEmailService
    {
        private readonly EmailSendResult _result;
        public string? LastRecipient { get; private set; }
        public string? LastSubject { get; private set; }

        public FakeEmailService(EmailSendResult result)
        {
            _result = result;
        }

        public Task<EmailSendResult> SendEmailAsync(
            string toEmail,
            string subject,
            string htmlBody,
            CancellationToken cancellationToken = default)
        {
            LastRecipient = toEmail;
            LastSubject = subject;
            return Task.FromResult(_result);
        }
    }

    private static SiteTrackDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<SiteTrackDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new SiteTrackDbContext(options);
    }

    [Fact]
    public async Task NotifyAsync_SystemChannel_PersistsSentUnreadNotification()
    {
        await using var db = CreateContext(nameof(NotifyAsync_SystemChannel_PersistsSentUnreadNotification));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var service = new NotificationService(db, new FakeEmailService(new EmailSendResult(true)));

        var log = await service.NotifyAsync(admin.Id, "LowStock", "Cement stock is low.", "System");

        Assert.Equal("Sent", log.Status);
        Assert.False(log.IsRead);
        Assert.Equal(2, await service.GetUnreadCountAsync(admin.Id));
    }

    [Fact]
    public async Task NotifyAsync_EmailSuccess_SendsAndPersistsSentLog()
    {
        await using var db = CreateContext(nameof(NotifyAsync_EmailSuccess_SendsAndPersistsSentLog));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var fakeEmail = new FakeEmailService(new EmailSendResult(true));
        var service = new NotificationService(db, fakeEmail);

        var log = await service.NotifyAsync(admin.Id, "OTP", "Your OTP is 123456", "Email", "SiteTrack OTP");

        Assert.Equal("Sent", log.Status);
        Assert.Equal(admin.Email, fakeEmail.LastRecipient);
        Assert.Equal("SiteTrack OTP", fakeEmail.LastSubject);
    }

    [Fact]
    public async Task NotifyAsync_EmailFailure_LogsFailedStatusWithoutThrowing()
    {
        await using var db = CreateContext(nameof(NotifyAsync_EmailFailure_LogsFailedStatusWithoutThrowing));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var fakeEmail = new FakeEmailService(new EmailSendResult(false, "Missing SMTP password"));
        var service = new NotificationService(db, fakeEmail);

        var log = await service.NotifyAsync(admin.Id, "OTP", "OTP dispatch", "Email");

        Assert.Equal("Failed", log.Status);
        Assert.Contains("Missing SMTP password", log.Message);
    }

    [Fact]
    public async Task MarkAsReadAndMarkAllAsRead_UpdateUnreadCountsAccurately()
    {
        await using var db = CreateContext(nameof(MarkAsReadAndMarkAllAsRead_UpdateUnreadCountsAccurately));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var service = new NotificationService(db, new FakeEmailService(new EmailSendResult(true)));

        var extra = await service.NotifyAsync(admin.Id, "System", "Test alert 2", "System");
        Assert.Equal(2, await service.GetUnreadCountAsync(admin.Id));

        Assert.True(await service.MarkAsReadAsync(extra.Id, admin.Id));
        Assert.Equal(1, await service.GetUnreadCountAsync(admin.Id));

        var updatedAll = await service.MarkAllAsReadAsync(admin.Id);
        Assert.Equal(1, updatedAll);
        Assert.Equal(0, await service.GetUnreadCountAsync(admin.Id));
    }

    [Fact]
    public async Task QueueEmailNotificationAsync_EnqueuesItemAndPersistsQueuedStatus()
    {
        await using var db = CreateContext(nameof(QueueEmailNotificationAsync_EnqueuesItemAndPersistsQueuedStatus));
        await DbInitializer.SeedAsync(db);
        var admin = await db.Users.FirstAsync(u => u.Role == "Admin");
        var queue = new BackgroundEmailQueue();
        var service = new NotificationService(db, new FakeEmailService(new EmailSendResult(true)), queue);

        var log = await service.QueueEmailNotificationAsync(
            admin.Id,
            "OTP",
            "Queued OTP",
            "OTP Subject",
            admin.Email,
            "<p>123456</p>");

        Assert.Equal("Queued", log.Status);
        Assert.Equal("Email", log.Channel);
    }

    [Fact]
    public async Task MailKitEmailService_MissingCredentials_ReturnsControlledFailure()
    {
        var service = new MailKitEmailService(
            Options.Create(new SmtpOptions { Host = "smtp.gmail.com", Username = "", Password = "" }),
            NullLogger<MailKitEmailService>.Instance);

        var result = await service.SendEmailAsync("test@example.com", "Test", "<p>Hi</p>");

        Assert.False(result.Success);
        Assert.Contains("SMTP credentials are not configured", result.ErrorMessage);
    }
}
