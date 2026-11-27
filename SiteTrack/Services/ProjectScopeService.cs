using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;

namespace SiteTrack.Services;

public interface IProjectScopeService
{
    Task<IReadOnlyList<int>> GetAccessibleProjectIdsAsync(
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<bool> HasProjectAccessAsync(
        int userId,
        bool isAdmin,
        int projectId,
        CancellationToken cancellationToken = default);

    IQueryable<Project> ScopeProjects(IQueryable<Project> query, int userId, bool isAdmin);
}

/// <summary>
/// Enforces role-based project scoping across the system:
/// Administrators see all projects; Site Managers are restricted to active project_managers assignments.
/// </summary>
public class ProjectScopeService : IProjectScopeService
{
    private readonly SiteTrackDbContext _context;

    public ProjectScopeService(SiteTrackDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<int>> GetAccessibleProjectIdsAsync(
        int userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (isAdmin)
        {
            return await _context.Projects
                .AsNoTracking()
                .Select(p => p.Id)
                .ToListAsync(cancellationToken);
        }

        return await _context.ProjectManagers
            .AsNoTracking()
            .Where(pm => pm.UserId == userId && pm.Status == "Active")
            .Select(pm => pm.ProjectId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasProjectAccessAsync(
        int userId,
        bool isAdmin,
        int projectId,
        CancellationToken cancellationToken = default)
    {
        if (isAdmin)
        {
            return await _context.Projects
                .AsNoTracking()
                .AnyAsync(p => p.Id == projectId, cancellationToken);
        }

        return await _context.ProjectManagers
            .AsNoTracking()
            .AnyAsync(pm => pm.UserId == userId && pm.ProjectId == projectId && pm.Status == "Active", cancellationToken);
    }

    public IQueryable<Project> ScopeProjects(IQueryable<Project> query, int userId, bool isAdmin)
    {
        if (isAdmin)
        {
            return query;
        }

        var assignedIds = _context.ProjectManagers
            .Where(pm => pm.UserId == userId && pm.Status == "Active")
            .Select(pm => pm.ProjectId);

        return query.Where(p => assignedIds.Contains(p.Id));
    }
}
