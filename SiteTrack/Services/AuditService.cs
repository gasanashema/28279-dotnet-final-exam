using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;

namespace SiteTrack.Services;

public interface IAuditService
{
    Task RecordAsync(
        int? actorUserId,
        string action,
        string entityName,
        int? entityId,
        string summary,
        CancellationToken cancellationToken = default);

    Task<List<AuditLog>> QueryAsync(
        int? actorUserId = null,
        string? entityName = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int take = 150,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Persists and queries immutable system-wide audit trail entries in audit_logs.
/// </summary>
public class AuditService : IAuditService
{
    private readonly SiteTrackDbContext _context;

    public AuditService(SiteTrackDbContext context)
    {
        _context = context;
    }

    public async Task RecordAsync(
        int? actorUserId,
        string action,
        string entityName,
        int? entityId,
        string summary,
        CancellationToken cancellationToken = default)
    {
        var entry = new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Summary = summary.Length > 500 ? summary[..500] : summary,
            CreatedAt = DateTime.UtcNow
        };

        _context.AuditLogs.Add(entry);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<AuditLog>> QueryAsync(
        int? actorUserId = null,
        string? entityName = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int take = 150,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs
            .AsNoTracking()
            .IgnoreQueryFilters()
            .AsQueryable();

        if (actorUserId.HasValue)
        {
            query = query.Where(a => a.ActorUserId == actorUserId.Value);
        }

        if (!string.IsNullOrWhiteSpace(entityName))
        {
            query = query.Where(a => a.EntityName == entityName);
        }

        if (fromDate.HasValue)
        {
            var startUtc = fromDate.Value.Date;
            query = query.Where(a => a.CreatedAt >= startUtc);
        }

        if (toDate.HasValue)
        {
            var endUtc = toDate.Value.Date.AddDays(1);
            query = query.Where(a => a.CreatedAt < endUtc);
        }

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Take(take)
            .Select(a => new AuditLog
            {
                Id = a.Id,
                ActorUserId = a.ActorUserId,
                Action = a.Action,
                EntityName = a.EntityName,
                EntityId = a.EntityId,
                Summary = a.Summary,
                CreatedAt = a.CreatedAt,
                ActorUser = a.ActorUser == null ? null : new User
                {
                    Id = a.ActorUser.Id,
                    FullName = a.ActorUser.FullName,
                    Username = a.ActorUser.Username
                }
            })
            .ToListAsync(cancellationToken);
    }
}
