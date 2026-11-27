using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

public class AccountController : Controller
{
    private readonly IAuthService _authService;
    private readonly SiteTrackDbContext _context;
    private readonly IAuditService _auditService;

    public AccountController(IAuthService authService, SiteTrackDbContext context, IAuditService auditService)
    {
        _authService = authService;
        _context = context;
        _auditService = auditService;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _authService.ValidateCredentialsAndSendOtpAsync(model.UsernameOrEmail, model.Password);
        if (!result.Success || result.User == null)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Invalid login attempt.");
            return View(model);
        }

        await SignInPendingOtpAsync(result.User, result.NotificationLogId);

        if (!result.EmailDispatched)
        {
            TempData["Error"] = $"Unable to send OTP email: {result.ErrorMessage}";
        }

        return RedirectToAction(nameof(VerifyOtp), new { returnUrl = model.ReturnUrl });
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyOtp(string? returnUrl = null)
    {
        var pendingAuth = await HttpContext.AuthenticateAsync(AuthSchemes.OtpPending);
        if (!pendingAuth.Succeeded || pendingAuth.Principal == null)
        {
            TempData["Error"] = "Please sign in with your username and password first.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var email = pendingAuth.Principal.FindFirstValue(ClaimTypes.Email) ?? "";
        int.TryParse(pendingAuth.Principal.FindFirstValue("otp_log_id"), out var logId);

        var (status, error) = await GetOtpDeliveryDetailsAsync(logId);

        return View(new VerifyOtpViewModel
        {
            MaskedEmail = MaskEmail(email),
            ReturnUrl = returnUrl,
            NotificationLogId = logId > 0 ? logId : null,
            DeliveryStatus = status,
            DeliveryError = error
        });
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> OtpDeliveryStatus()
    {
        var pendingAuth = await HttpContext.AuthenticateAsync(AuthSchemes.OtpPending);
        if (!pendingAuth.Succeeded || pendingAuth.Principal == null)
        {
            return Unauthorized();
        }

        int.TryParse(pendingAuth.Principal.FindFirstValue("otp_log_id"), out var logId);
        var (status, error) = await GetOtpDeliveryDetailsAsync(logId);
        return Json(new { status, error });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel model)
    {
        var pendingAuth = await HttpContext.AuthenticateAsync(AuthSchemes.OtpPending);
        if (!pendingAuth.Succeeded || pendingAuth.Principal == null)
        {
            TempData["Error"] = "Your OTP session expired. Please sign in again.";
            return RedirectToAction(nameof(Login), new { returnUrl = model.ReturnUrl });
        }

        var email = pendingAuth.Principal.FindFirstValue(ClaimTypes.Email) ?? "";
        model.MaskedEmail = MaskEmail(email);
        int.TryParse(pendingAuth.Principal.FindFirstValue("otp_log_id"), out var logId);
        model.NotificationLogId = logId > 0 ? logId : null;
        (model.DeliveryStatus, model.DeliveryError) = await GetOtpDeliveryDetailsAsync(logId);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!int.TryParse(pendingAuth.Principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return RedirectToAction(nameof(Login));
        }

        var verifyResult = await _authService.VerifyOtpAsync(userId, model.OtpCode);
        if (!verifyResult.Success || verifyResult.User == null)
        {
            ModelState.AddModelError(nameof(model.OtpCode), verifyResult.ErrorMessage ?? "OTP verification failed.");
            return View(model);
        }

        await HttpContext.SignOutAsync(AuthSchemes.OtpPending);

        var principal = _authService.BuildPrincipal(
            verifyResult.User,
            verifyResult.GrantedPermissions,
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });

        await _auditService.RecordAsync(
            verifyResult.User.Id,
            "Auth",
            "User",
            verifyResult.User.Id,
            $"Signed in after email OTP verification ({verifyResult.User.Username}).");

        TempData["Success"] = $"Welcome back, {verifyResult.User.FullName}.";
        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendOtp(string? returnUrl = null)
    {
        var pendingAuth = await HttpContext.AuthenticateAsync(AuthSchemes.OtpPending);
        if (!pendingAuth.Succeeded || pendingAuth.Principal == null ||
            !int.TryParse(pendingAuth.Principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            TempData["Error"] = "Please sign in with your username and password first.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var resend = await _authService.ResendOtpAsync(userId);
        if (resend.User != null)
        {
            await SignInPendingOtpAsync(resend.User, resend.NotificationLogId);
        }

        if (!resend.Success || !resend.EmailDispatched)
        {
            TempData["Error"] = $"Could not resend OTP email: {resend.ErrorMessage}";
        }

        return RedirectToAction(nameof(VerifyOtp), new { returnUrl });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid))
        {
            await _auditService.RecordAsync(uid, "Auth", "User", uid, $"Signed out ({User.FindFirstValue("username") ?? uid.ToString()}).");
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignOutAsync(AuthSchemes.OtpPending);
        TempData["Success"] = "You have been signed out.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task SignInPendingOtpAsync(Models.User user, int? notificationLogId)
    {
        var pendingClaims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new("username", user.Username),
            new("otp_log_id", (notificationLogId ?? 0).ToString())
        };
        var pendingIdentity = new ClaimsIdentity(pendingClaims, AuthSchemes.OtpPending);
        await HttpContext.SignInAsync(
            AuthSchemes.OtpPending,
            new ClaimsPrincipal(pendingIdentity),
            new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(10) });
    }

    private async Task<(string Status, string? Error)> GetOtpDeliveryDetailsAsync(int logId)
    {
        if (logId <= 0)
        {
            return ("Sent", null);
        }

        var log = await _context.NotificationLogs
            .AsNoTracking()
            .Where(n => n.Id == logId)
            .Select(n => new { n.Status, n.Message })
            .FirstOrDefaultAsync();

        if (log == null)
        {
            return ("Queued", null);
        }

        string? error = null;
        if (string.Equals(log.Status, "Failed", StringComparison.OrdinalIgnoreCase))
        {
            var marker = "(SMTP error:";
            var idx = log.Message.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            error = idx >= 0
                ? log.Message[(idx + marker.Length)..].Trim().TrimEnd(')')
                : log.Message;
        }

        return (log.Status, error);
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    private static string MaskEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            return email;
        }

        var parts = email.Split('@');
        var local = parts[0];
        var maskedLocal = local.Length <= 2
            ? $"{local[0]}***"
            : $"{local[..2]}***{local[^1]}";
        return $"{maskedLocal}@{parts[1]}";
    }
}
