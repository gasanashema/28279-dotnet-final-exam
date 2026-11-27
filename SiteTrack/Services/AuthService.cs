using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;
using SiteTrack.Security;

namespace SiteTrack.Services;

public static class AuthSchemes
{
    public const string OtpPending = "OtpPending";
}

public record CredentialLoginResult(
    bool Success,
    User? User,
    bool EmailDispatched,
    string? ErrorMessage,
    int? NotificationLogId = null,
    string? DeliveryStatus = null);

public record OtpVerifyResult(
    bool Success,
    User? User,
    List<string> GrantedPermissions,
    string? ErrorMessage);

public interface IAuthService
{
    Task<CredentialLoginResult> ValidateCredentialsAndSendOtpAsync(
        string usernameOrEmail,
        string password,
        CancellationToken cancellationToken = default);

    Task<CredentialLoginResult> ResendOtpAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<OtpVerifyResult> VerifyOtpAsync(
        int userId,
        string otpCode,
        CancellationToken cancellationToken = default);

    ClaimsPrincipal BuildPrincipal(User user, IEnumerable<string> grantedPermissions, string authenticationScheme);
}

/// <summary>
/// Handles credential validation, single-use expiring OTP issuance via queued Gmail SMTP, and claims building.
/// </summary>
public class AuthService : IAuthService
{
    private const int OtpExpiryMinutes = 5;
    private readonly SiteTrackDbContext _context;
    private readonly INotificationService _notificationService;

    public AuthService(SiteTrackDbContext context, INotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public async Task<CredentialLoginResult> ValidateCredentialsAndSendOtpAsync(
        string usernameOrEmail,
        string password,
        CancellationToken cancellationToken = default)
    {
        var identifier = (usernameOrEmail ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(password))
        {
            return new CredentialLoginResult(false, null, false, "Username/email and password are required.");
        }

        // Direct comparison leverages MySQL/MariaDB unique indexes without full-table LOWER() scans.
        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Username == identifier || u.Email == identifier)
            .Select(u => new User
            {
                Id = u.Id,
                FullName = u.FullName,
                Username = u.Username,
                Email = u.Email,
                PasswordHash = u.PasswordHash,
                Role = u.Role,
                Status = u.Status
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            return new CredentialLoginResult(false, null, false, "Invalid username/email or password.");
        }

        if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return new CredentialLoginResult(false, null, false, "Your account is deactivated. Please contact an Administrator.");
        }

        var (dispatched, smtpError, logId, deliveryStatus) = await IssueAndSendOtpAsync(user, cancellationToken);
        return new CredentialLoginResult(true, user, dispatched, smtpError, logId, deliveryStatus);
    }

    public async Task<CredentialLoginResult> ResendOtpAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new User
            {
                Id = u.Id,
                FullName = u.FullName,
                Username = u.Username,
                Email = u.Email,
                Role = u.Role,
                Status = u.Status
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null || !string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return new CredentialLoginResult(false, null, false, "User account is unavailable or deactivated.");
        }

        var (dispatched, smtpError, logId, deliveryStatus) = await IssueAndSendOtpAsync(user, cancellationToken);
        return new CredentialLoginResult(true, user, dispatched, smtpError, logId, deliveryStatus);
    }

    public async Task<OtpVerifyResult> VerifyOtpAsync(
        int userId,
        string otpCode,
        CancellationToken cancellationToken = default)
    {
        var cleanedCode = (otpCode ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(cleanedCode))
        {
            return new OtpVerifyResult(false, null, new(), "OTP code is required.");
        }

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new User
            {
                Id = u.Id,
                FullName = u.FullName,
                Username = u.Username,
                Email = u.Email,
                Role = u.Role,
                Status = u.Status
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null || !string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return new OtpVerifyResult(false, null, new(), "User account is unavailable or deactivated.");
        }

        var otpRecord = await _context.OtpVerifications
            .Where(o => o.UserId == userId && o.OtpCode == cleanedCode)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (otpRecord == null)
        {
            return new OtpVerifyResult(false, null, new(), "Invalid OTP code.");
        }

        if (otpRecord.IsUsed)
        {
            return new OtpVerifyResult(false, null, new(), "This OTP code has already been used.");
        }

        if (otpRecord.ExpiresAt <= DateTime.UtcNow)
        {
            otpRecord.IsUsed = true;
            await _context.SaveChangesAsync(cancellationToken);
            return new OtpVerifyResult(false, null, new(), "This OTP code has expired. Please request a new code.");
        }

        otpRecord.IsUsed = true;
        await _context.SaveChangesAsync(cancellationToken);

        var userPermissionRows = await _context.UserPermissions
            .AsNoTracking()
            .Where(up => up.UserId == user.Id)
            .Select(up => new { up.PermissionKey, up.IsGranted })
            .ToListAsync(cancellationToken);

        var permissions = userPermissionRows.Count > 0
            ? userPermissionRows.Where(up => up.IsGranted).Select(up => up.PermissionKey).ToList()
            : PermissionCatalog.GetDefaultsForRole(user.Role).ToList();

        return new OtpVerifyResult(true, user, permissions, null);
    }

    public ClaimsPrincipal BuildPrincipal(User user, IEnumerable<string> grantedPermissions, string authenticationScheme)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new("username", user.Username),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };

        foreach (var permission in grantedPermissions.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            claims.Add(new Claim("permission", permission));
        }

        var identity = new ClaimsIdentity(claims, authenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    private async Task<(bool Dispatched, string? Error, int LogId, string Status)> IssueAndSendOtpAsync(User user, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        // Invalidate prior unused OTPs efficiently; fallback gracefully on InMemory provider.
        if (_context.Database.IsRelational())
        {
            await _context.OtpVerifications
                .Where(o => o.UserId == user.Id && !o.IsUsed)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.IsUsed, true), cancellationToken);
        }
        else
        {
            var previousUnused = await _context.OtpVerifications
                .Where(o => o.UserId == user.Id && !o.IsUsed)
                .ToListAsync(cancellationToken);

            foreach (var oldOtp in previousUnused)
            {
                oldOtp.IsUsed = true;
            }
        }

        var otpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString("D6");
        var otp = new OtpVerification
        {
            UserId = user.Id,
            OtpCode = otpCode,
            ExpiresAt = now.AddMinutes(OtpExpiryMinutes),
            IsUsed = false,
            CreatedAt = now
        };

        _context.OtpVerifications.Add(otp);
        await _context.SaveChangesAsync(cancellationToken);

        var htmlBody =
            $"<div style='font-family:sans-serif;max-width:520px;margin:auto;padding:24px;border:1px solid #E5E9F2;border-radius:12px;'>" +
            $"<h2 style='color:#1D63ED;margin-top:0;'>SiteTrack Login Verification</h2>" +
            $"<p>Hello <strong>{WebUtility.HtmlEncode(user.FullName)}</strong>,</p>" +
            $"<p>Use the following one-time verification code to complete your sign-in:</p>" +
            $"<div style='font-size:28px;font-weight:700;letter-spacing:6px;background:#EEF4FF;color:#1D63ED;padding:14px 20px;border-radius:10px;text-align:center;margin:16px 0;'>{otpCode}</div>" +
            $"<p style='color:#64748B;font-size:13px;'>This code expires in {OtpExpiryMinutes} minutes and can only be used once.</p>" +
            $"</div>";

        var log = await _notificationService.QueueEmailNotificationAsync(
            user.Id,
            "OTP",
            $"Login OTP verification email requested for {user.Username} ({user.Email}).",
            "SiteTrack Login Verification Code (OTP)",
            user.Email,
            htmlBody,
            cancellationToken);

        if (string.Equals(log.Status, "Failed", StringComparison.OrdinalIgnoreCase))
        {
            return (false, log.Message, log.Id, log.Status);
        }

        return (true, null, log.Id, log.Status);
    }
}
