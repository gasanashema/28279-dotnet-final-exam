using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly INotificationService _notificationService;
    private readonly SiteTrackDbContext _context;

    public NotificationsController(INotificationService notificationService, SiteTrackDbContext context)
    {
        _notificationService = notificationService;
        _context = context;
    }

    private int? GetScopedUserId()
    {
        if (User.Identity?.IsAuthenticated == true && !User.IsInRole("Admin"))
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(idClaim, out var parsedId))
            {
                return parsedId;
            }
        }

        return null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? eventType, string? status)
    {
        var scopedUserId = GetScopedUserId();
        var notifications = await _notificationService.GetNotificationsAsync(scopedUserId, eventType, status);
        var unreadCount = string.IsNullOrWhiteSpace(eventType) && string.IsNullOrWhiteSpace(status)
            ? notifications.Count(n => !n.IsRead)
            : await _notificationService.GetUnreadCountAsync(scopedUserId);

        // Cache unread count on HttpContext so NotificationBadgeViewComponent avoids a duplicate COUNT(*) query.
        HttpContext.Items["CachedUnreadNotificationCount"] = unreadCount;

        var users = await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .Select(u => new SiteTrack.Models.User
            {
                Id = u.Id,
                FullName = u.FullName,
                Role = u.Role
            })
            .ToListAsync();

        var vm = new NotificationsIndexViewModel
        {
            EventType = eventType,
            Status = status,
            UnreadCount = unreadCount,
            Notifications = notifications,
            TestUserId = users.FirstOrDefault()?.Id ?? 0,
            AvailableUsers = users
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id, string? eventType, string? status)
    {
        var updated = await _notificationService.MarkAsReadAsync(id, GetScopedUserId());
        if (updated)
        {
            TempData["Success"] = "Notification marked as read.";
        }
        else
        {
            TempData["Error"] = "Notification was not found.";
        }

        return RedirectToAction(nameof(Index), new { eventType, status });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead(string? eventType, string? status)
    {
        var count = await _notificationService.MarkAllAsReadAsync(GetScopedUserId());
        TempData["Success"] = count > 0
            ? $"Marked {count} notification(s) as read."
            : "All notifications are already read.";

        return RedirectToAction(nameof(Index), new { eventType, status });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendTest(NotificationsIndexViewModel model)
    {
        if (model.TestUserId <= 0 || string.IsNullOrWhiteSpace(model.TestMessage))
        {
            TempData["Error"] = "Please select a recipient user and enter a message.";
            return RedirectToAction(nameof(Index));
        }

        var log = await _notificationService.NotifyAsync(
            model.TestUserId,
            "System",
            model.TestMessage.Trim(),
            model.TestChannel,
            "SiteTrack Test Notification",
            model.TestRecipientEmail?.Trim());

        if (log.Status == "Sent")
        {
            TempData["Success"] = $"Notification dispatched via {log.Channel} and recorded in notification_logs.";
        }
        else
        {
            TempData["Error"] = $"Notification logged as Failed: {log.Message}";
        }

        return RedirectToAction(nameof(Index));
    }
}
