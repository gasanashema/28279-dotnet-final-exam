using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;
using SiteTrack.Services;

namespace SiteTrack.Tests;

public class AuthServiceTests
{
    private sealed class StubEmailService : IEmailService
    {
        public string? LastHtmlBody { get; private set; }

        public Task<EmailSendResult> SendEmailAsync(
            string toEmail,
            string subject,
            string htmlBody,
            CancellationToken cancellationToken = default)
        {
            LastHtmlBody = htmlBody;
            return Task.FromResult(new EmailSendResult(true));
        }
    }

    private static (SiteTrackDbContext Db, AuthService Auth, StubEmailService Email) CreateSut(string dbName)
    {
        var options = new DbContextOptionsBuilder<SiteTrackDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        var db = new SiteTrackDbContext(options);
        var email = new StubEmailService();
        var notifications = new NotificationService(db, email);
        var auth = new AuthService(db, notifications);
        return (db, auth, email);
    }

    [Fact]
    public async Task ValidateCredentials_ValidActiveUser_CreatesOtpAndDispatchesEmail()
    {
        var (db, auth, email) = CreateSut(nameof(ValidateCredentials_ValidActiveUser_CreatesOtpAndDispatchesEmail));
        await DbInitializer.SeedAsync(db);

        var result = await auth.ValidateCredentialsAndSendOtpAsync("admin", "Admin@123");

        Assert.True(result.Success);
        Assert.True(result.EmailDispatched);
        Assert.NotNull(result.User);
        var otp = await db.OtpVerifications.SingleAsync(o => o.UserId == result.User!.Id);
        Assert.False(otp.IsUsed);
        Assert.Equal(6, otp.OtpCode.Length);
        Assert.Contains(otp.OtpCode, email.LastHtmlBody);
    }

    [Fact]
    public async Task ValidateCredentials_WrongPassword_FailsWithoutCreatingOtp()
    {
        var (db, auth, _) = CreateSut(nameof(ValidateCredentials_WrongPassword_FailsWithoutCreatingOtp));
        await DbInitializer.SeedAsync(db);

        var result = await auth.ValidateCredentialsAndSendOtpAsync("admin", "WrongPass!");

        Assert.False(result.Success);
        Assert.Equal(0, await db.OtpVerifications.CountAsync());
    }

    [Fact]
    public async Task ValidateCredentials_InactiveUser_IsBlocked()
    {
        var (db, auth, _) = CreateSut(nameof(ValidateCredentials_InactiveUser_IsBlocked));
        await DbInitializer.SeedAsync(db);

        var manager = await db.Users.FirstAsync(u => u.Username == "jmugisha");
        manager.Status = "Inactive";
        await db.SaveChangesAsync();

        var result = await auth.ValidateCredentialsAndSendOtpAsync("jmugisha", "Manager@123");

        Assert.False(result.Success);
        Assert.Contains("deactivated", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task VerifyOtp_ValidCodeSucceedsOnceAndRejectsReuse()
    {
        var (db, auth, _) = CreateSut(nameof(VerifyOtp_ValidCodeSucceedsOnceAndRejectsReuse));
        await DbInitializer.SeedAsync(db);

        var login = await auth.ValidateCredentialsAndSendOtpAsync("admin", "Admin@123");
        var otp = await db.OtpVerifications.SingleAsync(o => o.UserId == login.User!.Id);

        var firstVerify = await auth.VerifyOtpAsync(login.User!.Id, otp.OtpCode);
        Assert.True(firstVerify.Success);

        var reuseVerify = await auth.VerifyOtpAsync(login.User!.Id, otp.OtpCode);
        Assert.False(reuseVerify.Success);
        Assert.Contains("already been used", reuseVerify.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task VerifyOtp_ExpiredCode_IsRejected()
    {
        var (db, auth, _) = CreateSut(nameof(VerifyOtp_ExpiredCode_IsRejected));
        await DbInitializer.SeedAsync(db);

        var admin = await db.Users.FirstAsync(u => u.Username == "admin");
        db.OtpVerifications.Add(new OtpVerification
        {
            UserId = admin.Id,
            OtpCode = "654321",
            ExpiresAt = DateTime.UtcNow.AddMinutes(-2),
            IsUsed = false
        });
        await db.SaveChangesAsync();

        var verify = await auth.VerifyOtpAsync(admin.Id, "654321");

        Assert.False(verify.Success);
        Assert.Contains("expired", verify.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }
}
