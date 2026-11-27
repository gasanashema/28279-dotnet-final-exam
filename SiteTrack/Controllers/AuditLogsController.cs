using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

[Authorize(Roles = "Admin")]
public class AuditLogsController : Controller
{
    private readonly IAuditService _auditService;
    private readonly SiteTrackDbContext _context;

    public AuditLogsController(IAuditService auditService, SiteTrackDbContext context)
    {
        _auditService = auditService;
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? actorUserId, string? entityName, DateTime? fromDate, DateTime? toDate)
    {
        var logs = await _auditService.QueryAsync(actorUserId, entityName, fromDate, toDate);
        var users = await _context.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .OrderBy(u => u.FullName)
            .Select(u => new User { Id = u.Id, FullName = u.FullName, Username = u.Username })
            .ToListAsync();

        var entityNames = await _context.AuditLogs
            .AsNoTracking()
            .Select(a => a.EntityName)
            .Distinct()
            .OrderBy(n => n)
            .ToListAsync();

        return View(new AuditLogsIndexViewModel
        {
            ActorUserId = actorUserId,
            EntityName = entityName,
            FromDate = fromDate,
            ToDate = toDate,
            Logs = logs,
            Users = users,
            EntityNames = entityNames
        });
    }
}
