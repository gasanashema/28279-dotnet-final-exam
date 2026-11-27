using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;

namespace SiteTrack.Services;

public interface INotificationService
{
    Task<NotificationLog> NotifyAsync(
        int userId,
        string eventType,
        string message,
        string channel = "System",
        string? emailSubject = null,
        string? recipientEmail = null,
        string? emailHtmlBody = null,
        CancellationToken cancellationToken = default);

    Task<NotificationLog> QueueEmailNotificationAsync(
        int userId,
        string eventType,
        string message,
        string emailSubject,
        string recipientEmail,
        string emailHtmlBody,
        CancellationToken cancellationToken = default);

    Task<List<NotificationLog>> GetNotificationsAsync(
        int? userId = null,
        string? eventType = null,
        string? status = null,
        int take = 100,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(int? userId = null, CancellationToken cancellationToken = default);
    Task<bool> MarkAsReadAsync(int notificationId, int? userId = null, CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(int? userId = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Persists system and email notification events to notification_logs with optimized projection queries and async email queuing.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly SiteTrackDbContext _context;
    private readonly IEmailService _emailService;
    private readonly IBackgroundEmailQueue? _emailQueue;

    public NotificationService(
        SiteTrackDbContext context,
        IEmailService emailService,
        IBackgroundEmailQueue? emailQueue = null)
    {
        _context = context;
        _emailService = emailService;
        _emailQueue = emailQueue;
    }

    public async Task<NotificationLog> NotifyAsync(
        int userId,
        string eventType,
        string message,
        string channel = "System",
        string? emailSubject = null,
        string? recipientEmail = null,
        string? emailHtmlBody = null,
        CancellationToken cancellationToken = default)
    {
        var deliveryStatus = "Sent";
        var finalMessage = message;

        if (string.Equals(channel, "Email", StringComparison.OrdinalIgnoreCase))
        {
            var targetEmail = recipientEmail;
            if (string.IsNullOrWhiteSpace(targetEmail))
            {
                targetEmail = await _context.Users
                    .AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => u.Email)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(targetEmail))
            {
                deliveryStatus = "Failed";
                finalMessage = $"{message} (Email skipped: user email not found)";
            }
            else
            {
                var subject = string.IsNullOrWhiteSpace(emailSubject) ? $"SiteTrack: {eventType}" : emailSubject;
                var body = string.IsNullOrWhiteSpace(emailHtmlBody)
                    ? $"<p>{System.Net.WebUtility.HtmlEncode(message)}</p>"
                    : emailHtmlBody;

                var sendResult = await _emailService.SendEmailAsync(targetEmail, subject, body, cancellationToken);
                if (!sendResult.Success)
                {
                    deliveryStatus = "Failed";
                    finalMessage = $"{message} (SMTP error: {sendResult.ErrorMessage})";
                }
            }
        }

        var log = new NotificationLog
        {
            UserId = userId,
            EventType = eventType,
            Message = finalMessage,
            Channel = channel,
            Status = deliveryStatus,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.NotificationLogs.Add(log);
        await _context.SaveChangesAsync(cancellationToken);
        return log;
    }

    public async Task<NotificationLog> QueueEmailNotificationAsync(
        int userId,
        string eventType,
        string message,
        string emailSubject,
        string recipientEmail,
        string emailHtmlBody,
        CancellationToken cancellationToken = default)
    {
        if (_emailQueue == null)
        {
            return await NotifyAsync(userId, eventType, message, "Email", emailSubject, recipientEmail, emailHtmlBody, cancellationToken);
        }

        var log = new NotificationLog
        {
            UserId = userId,
            EventType = eventType,
            Message = message,
            Channel = "Email",
            Status = "Queued",
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.NotificationLogs.Add(log);
        await _context.SaveChangesAsync(cancellationToken);

        await _emailQueue.EnqueueAsync(
            new QueuedEmailNotification(log.Id, recipientEmail, emailSubject, emailHtmlBody),
            cancellationToken);

        return log;
    }

    public async Task<List<NotificationLog>> GetNotificationsAsync(
        int? userId = null,
        string? eventType = null,
        string? status = null,
        int take = 100,
        CancellationToken cancellationToken = default)
    {
        var query = _context.NotificationLogs
            .AsNoTracking()
            .IgnoreQueryFilters()
            .AsQueryable();

        if (userId.HasValue)
        {
            query = query.Where(n => n.UserId == userId.Value);
        }

        if (!string.IsNullOrWhiteSpace(eventType))
        {
            query = query.Where(n => n.EventType == eventType);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(n => n.Status == status);
        }

        // Project only the needed recipient FullName instead of pulling the full User entity (password hash, etc.).
        return await query
            .OrderByDescending(n => n.CreatedAt)
            .Take(take)
            .Select(n => new NotificationLog
            {
                Id = n.Id,
                UserId = n.UserId,
                EventType = n.EventType,
                Message = n.Message,
                Channel = n.Channel,
                Status = n.Status,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt,
                User = n.User == null ? null : new User
                {
                    Id = n.User.Id,
                    FullName = n.User.FullName
                }
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(int? userId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.NotificationLogs.AsNoTracking().Where(n => !n.IsRead);
        if (userId.HasValue)
        {
            query = query.Where(n => n.UserId == userId.Value);
        }

        return await query.CountAsync(cancellationToken);
    }

    public async Task<bool> MarkAsReadAsync(int notificationId, int? userId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.NotificationLogs.Where(n => n.Id == notificationId);
        if (userId.HasValue)
        {
            query = query.Where(n => n.UserId == userId.Value);
        }

        var log = await query.FirstOrDefaultAsync(cancellationToken);
        if (log == null)
        {
            return false;
        }

        if (!log.IsRead)
        {
            log.IsRead = true;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task<int> MarkAllAsReadAsync(int? userId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.NotificationLogs.Where(n => !n.IsRead);
        if (userId.HasValue)
        {
            query = query.Where(n => n.UserId == userId.Value);
        }

        var items = await query.ToListAsync(cancellationToken);
        if (items.Count == 0)
        {
            return 0;
        }

        foreach (var item in items)
        {
            item.IsRead = true;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return items.Count;
    }
}
