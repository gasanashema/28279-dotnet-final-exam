using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;

namespace SiteTrack.Services;

public enum TaskDeadlineState
{
    OnTrack,
    Approaching,
    Overdue,
    Completed
}

public interface ITaskService
{
    TaskDeadlineState GetDeadlineState(ProjectTask task, DateTime? asOfUtc = null);

    Task<int> NotifyForTaskIfDueOrOverdueAsync(
        ProjectTask task,
        DateTime? asOfUtc = null,
        CancellationToken cancellationToken = default);

    Task<int> ScanAndNotifyUpcomingAndOverdueTasksAsync(
        IReadOnlyList<int>? scopedProjectIds = null,
        DateTime? asOfUtc = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Evaluates project task deadlines (approaching <= 48h and overdue) and dispatches notifications via INotificationService.
/// </summary>
public class TaskService : ITaskService
{
    public static readonly string[] AllowedPriorities = ["Low", "Medium", "High", "Critical"];
    public static readonly string[] AllowedStatuses = ["Pending", "InProgress", "Completed"];

    private readonly SiteTrackDbContext _context;
    private readonly INotificationService? _notificationService;

    public TaskService(SiteTrackDbContext context, INotificationService? notificationService = null)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public TaskDeadlineState GetDeadlineState(ProjectTask task, DateTime? asOfUtc = null)
    {
        if (string.Equals(task.Status, "Completed", StringComparison.OrdinalIgnoreCase))
        {
            return TaskDeadlineState.Completed;
        }

        var referenceDate = (asOfUtc ?? DateTime.UtcNow).Date;
        var dueDate = task.DueDate.Date;

        if (dueDate < referenceDate)
        {
            return TaskDeadlineState.Overdue;
        }

        if (dueDate <= referenceDate.AddHours(48))
        {
            return TaskDeadlineState.Approaching;
        }

        return TaskDeadlineState.OnTrack;
    }

    public async Task<int> NotifyForTaskIfDueOrOverdueAsync(
        ProjectTask task,
        DateTime? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (_notificationService == null)
        {
            return 0;
        }

        var now = asOfUtc ?? DateTime.UtcNow;
        var state = GetDeadlineState(task, now);
        if (state != TaskDeadlineState.Overdue && state != TaskDeadlineState.Approaching)
        {
            return 0;
        }

        var projectName = await _context.Projects
            .AsNoTracking()
            .Where(p => p.Id == task.ProjectId)
            .Select(p => p.ProjectName)
            .FirstOrDefaultAsync(cancellationToken) ?? $"Project #{task.ProjectId}";

        var recipientIds = new HashSet<int>();
        if (task.AssignedToUserId.HasValue && task.AssignedToUserId.Value > 0)
        {
            recipientIds.Add(task.AssignedToUserId.Value);
        }

        if (state == TaskDeadlineState.Overdue || recipientIds.Count == 0)
        {
            var adminIds = await _context.Users
                .AsNoTracking()
                .Where(u => u.Role == "Admin" && u.Status == "Active")
                .Select(u => u.Id)
                .ToListAsync(cancellationToken);
            foreach (var aid in adminIds)
            {
                recipientIds.Add(aid);
            }
        }

        var eventType = state == TaskDeadlineState.Overdue ? "TaskOverdue" : "TaskDeadline";
        var marker = $"[Task #{task.Id}]";
        var todayUtc = now.Date;
        var message = state == TaskDeadlineState.Overdue
            ? $"{marker} Overdue task '{task.Title}' on {projectName} (was due {task.DueDate:yyyy-MM-dd}, {task.CompletionPercentage}% done)."
            : $"{marker} Task '{task.Title}' on {projectName} is due soon ({task.DueDate:yyyy-MM-dd}, {task.CompletionPercentage}% done).";

        var recipients = await _context.Users
            .AsNoTracking()
            .Where(u => recipientIds.Contains(u.Id) && u.Status == "Active")
            .Select(u => new { u.Id, u.FullName, u.Email })
            .ToListAsync(cancellationToken);

        var createdCount = 0;
        foreach (var recipient in recipients)
        {
            var alreadyNotifiedToday = await _context.NotificationLogs
                .AsNoTracking()
                .AnyAsync(n =>
                    n.UserId == recipient.Id &&
                    n.EventType == eventType &&
                    n.CreatedAt >= todayUtc &&
                    n.Message.Contains(marker),
                    cancellationToken);

            if (alreadyNotifiedToday)
            {
                continue;
            }

            await _notificationService.NotifyAsync(
                recipient.Id,
                eventType,
                message,
                "System",
                cancellationToken: cancellationToken);
            createdCount++;

            if (!string.IsNullOrWhiteSpace(recipient.Email))
            {
                var subject = state == TaskDeadlineState.Overdue
                    ? $"[SiteTrack] Overdue Task Alert: {task.Title}"
                    : $"[SiteTrack] Task Deadline Approaching: {task.Title}";
                var htmlBody = $"<p>Hello {System.Net.WebUtility.HtmlEncode(recipient.FullName)},</p><p>{System.Net.WebUtility.HtmlEncode(message)}</p>";
                await _notificationService.QueueEmailNotificationAsync(
                    recipient.Id,
                    eventType,
                    message,
                    subject,
                    recipient.Email,
                    htmlBody,
                    cancellationToken);
            }
        }

        return createdCount;
    }

    public async Task<int> ScanAndNotifyUpcomingAndOverdueTasksAsync(
        IReadOnlyList<int>? scopedProjectIds = null,
        DateTime? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        var now = asOfUtc ?? DateTime.UtcNow;
        var threshold = now.Date.AddHours(48);

        var query = _context.ProjectTasks
            .AsNoTracking()
            .Where(t => t.Status != "Completed" && t.DueDate <= threshold);

        if (scopedProjectIds != null)
        {
            query = query.Where(t => scopedProjectIds.Contains(t.ProjectId));
        }

        var tasks = await query.ToListAsync(cancellationToken);
        var sent = 0;
        foreach (var task in tasks)
        {
            sent += await NotifyForTaskIfDueOrOverdueAsync(task, now, cancellationToken);
        }

        return sent;
    }
}
