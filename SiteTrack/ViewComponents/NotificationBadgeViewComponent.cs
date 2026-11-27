using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Services;

namespace SiteTrack.ViewComponents;

/// <summary>
/// Renders the top-bar notification bell icon and live unread badge count.
/// </summary>
public class NotificationBadgeViewComponent : ViewComponent
{
    private readonly INotificationService _notificationService;

    public NotificationBadgeViewComponent(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (HttpContext.Items.TryGetValue("CachedUnreadNotificationCount", out var cached) && cached is int cachedCount)
        {
            return View(cachedCount);
        }

        int? userId = null;
        if (User.Identity?.IsAuthenticated == true && !User.IsInRole("Admin"))
        {
            var idClaim = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(idClaim, out var parsedId))
            {
                userId = parsedId;
            }
        }

        var count = await _notificationService.GetUnreadCountAsync(userId);
        return View(count);
    }
}
