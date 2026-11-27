using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;
using SiteTrack.Security;

namespace SiteTrack.Services;

public interface IPermissionService
{
    Task<bool> HasPermissionAsync(int userId, string role, string permissionKey, CancellationToken cancellationToken = default);
    Task<Dictionary<string, bool>> GetEffectivePermissionsAsync(int userId, string role, CancellationToken cancellationToken = default);
    Task EnsureDefaultPermissionsAsync(int userId, string role, CancellationToken cancellationToken = default);
    Task UpdateUserPermissionsAsync(int userId, IEnumerable<string> grantedKeys, int? actorUserId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Manages per-user granular permissions stored in user_permissions with role-based defaults.
/// </summary>
public class PermissionService : IPermissionService
{
    private readonly SiteTrackDbContext _context;
    private readonly IAuditService _auditService;

    public PermissionService(SiteTrackDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    public async Task<bool> HasPermissionAsync(
        int userId,
        string role,
        string permissionKey,
        CancellationToken cancellationToken = default)
    {
        var explicitGrant = await _context.UserPermissions
            .AsNoTracking()
            .Where(up => up.UserId == userId && up.PermissionKey == permissionKey)
            .Select(up => (bool?)up.IsGranted)
            .FirstOrDefaultAsync(cancellationToken);

        if (explicitGrant.HasValue)
        {
            return explicitGrant.Value;
        }

        return PermissionCatalog.GetDefaultsForRole(role)
            .Contains(permissionKey, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<Dictionary<string, bool>> GetEffectivePermissionsAsync(
        int userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var stored = await _context.UserPermissions
            .AsNoTracking()
            .Where(up => up.UserId == userId)
            .ToDictionaryAsync(up => up.PermissionKey, up => up.IsGranted, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var defaults = new HashSet<string>(PermissionCatalog.GetDefaultsForRole(role), StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        foreach (var def in PermissionCatalog.All)
        {
            result[def.Key] = stored.TryGetValue(def.Key, out var isGranted)
                ? isGranted
                : defaults.Contains(def.Key);
        }

        return result;
    }

    public async Task EnsureDefaultPermissionsAsync(int userId, string role, CancellationToken cancellationToken = default)
    {
        var existingKeys = await _context.UserPermissions
            .Where(up => up.UserId == userId)
            .Select(up => up.PermissionKey)
            .ToListAsync(cancellationToken);

        var existingSet = new HashSet<string>(existingKeys, StringComparer.OrdinalIgnoreCase);
        var defaults = new HashSet<string>(PermissionCatalog.GetDefaultsForRole(role), StringComparer.OrdinalIgnoreCase);

        var toAdd = PermissionCatalog.All
            .Where(def => !existingSet.Contains(def.Key))
            .Select(def => new UserPermission
            {
                UserId = userId,
                PermissionKey = def.Key,
                IsGranted = defaults.Contains(def.Key)
            })
            .ToList();

        if (toAdd.Count > 0)
        {
            _context.UserPermissions.AddRange(toAdd);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task UpdateUserPermissionsAsync(
        int userId,
        IEnumerable<string> grantedKeys,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var grantedSet = new HashSet<string>(grantedKeys ?? [], StringComparer.OrdinalIgnoreCase);
        var existing = await _context.UserPermissions
            .Where(up => up.UserId == userId)
            .ToDictionaryAsync(up => up.PermissionKey, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var def in PermissionCatalog.All)
        {
            var isGranted = grantedSet.Contains(def.Key);
            if (existing.TryGetValue(def.Key, out var row))
            {
                row.IsGranted = isGranted;
            }
            else
            {
                _context.UserPermissions.Add(new UserPermission
                {
                    UserId = userId,
                    PermissionKey = def.Key,
                    IsGranted = isGranted
                });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        var targetUsername = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.Username)
            .FirstOrDefaultAsync(cancellationToken) ?? $"User #{userId}";

        await _auditService.RecordAsync(
            actorUserId,
            "UpdatePermissions",
            "UserPermission",
            userId,
            $"Updated permissions for '{targetUsername}' ({grantedSet.Count}/{PermissionCatalog.All.Count} granted).",
            cancellationToken);
    }
}
