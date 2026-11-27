using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;

namespace SiteTrack.Services;

public record QueuedEmailNotification(
    int NotificationLogId,
    string RecipientEmail,
    string Subject,
    string HtmlBody);

public interface IBackgroundEmailQueue
{
    ValueTask EnqueueAsync(QueuedEmailNotification item, CancellationToken cancellationToken = default);
}

/// <summary>
/// In-process bounded channel dispatching queued emails asynchronously without blocking HTTP requests.
/// </summary>
public sealed class BackgroundEmailQueue : IBackgroundEmailQueue
{
    private readonly Channel<QueuedEmailNotification> _channel = Channel.CreateBounded<QueuedEmailNotification>(
        new BoundedChannelOptions(200) { FullMode = BoundedChannelFullMode.Wait });

    public ValueTask EnqueueAsync(QueuedEmailNotification item, CancellationToken cancellationToken = default)
        => _channel.Writer.WriteAsync(item, cancellationToken);

    public IAsyncEnumerable<QueuedEmailNotification> ReadAllAsync(CancellationToken cancellationToken)
        => _channel.Reader.ReadAllAsync(cancellationToken);
}

/// <summary>
/// Background worker sending queued SMTP emails and updating notification_logs delivery status.
/// </summary>
public sealed class BackgroundEmailWorker : BackgroundService
{
    private readonly BackgroundEmailQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BackgroundEmailWorker> _logger;

    public BackgroundEmailWorker(
        BackgroundEmailQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<BackgroundEmailWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var item in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                var db = scope.ServiceProvider.GetRequiredService<SiteTrackDbContext>();

                var result = await emailService.SendEmailAsync(item.RecipientEmail, item.Subject, item.HtmlBody, stoppingToken);

                var log = await db.NotificationLogs.FirstOrDefaultAsync(n => n.Id == item.NotificationLogId, stoppingToken);
                if (log != null)
                {
                    log.Status = result.Success ? "Sent" : "Failed";
                    if (!result.Success && !string.IsNullOrWhiteSpace(result.ErrorMessage))
                    {
                        log.Message = $"{log.Message} (SMTP error: {result.ErrorMessage})";
                    }

                    await db.SaveChangesAsync(stoppingToken);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Unhandled error processing queued email notification {LogId}", item.NotificationLogId);
            }
        }
    }
}
