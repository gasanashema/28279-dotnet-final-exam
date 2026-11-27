using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

public class AccountController : Controller
{
    private readonly IAuthService _authService;

    public AccountController(IAuthService authService)
    {
        _authService = authService;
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

        var pendingClaims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, result.User.Id.ToString()),
            new(ClaimTypes.Email, result.User.Email),
            new("username", result.User.Username)
        };
        var pendingIdentity = new ClaimsIdentity(pendingClaims, AuthSchemes.OtpPending);
        await HttpContext.SignInAsync(
            AuthSchemes.OtpPending,
            new ClaimsPrincipal(pendingIdentity),
            new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(10) });

        if (result.EmailDispatched)
        {
            TempData["Success"] = $"A 6-digit verification code was sent to {MaskEmail(result.User.Email)}.";
        }
        else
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
        return View(new VerifyOtpViewModel
        {
            MaskedEmail = MaskEmail(email),
            ReturnUrl = returnUrl
        });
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
        if (resend.Success && resend.EmailDispatched && resend.User != null)
        {
            TempData["Success"] = $"A new 6-digit verification code was sent to {MaskEmail(resend.User.Email)}.";
        }
        else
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

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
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
