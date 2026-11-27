using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

/// <summary>
/// Strictly read-only inventory audit ledger exposing all material stock movements
/// (IN, OUT, TRANSFER_IN, TRANSFER_OUT, WASTAGE, ADJUSTMENT) scoped to accessible projects.
/// </summary>
[Authorize]
public class StockMovementsController : Controller
{
    public static readonly string[] AllowedMovementTypes =
    [
        "IN",
        "OUT",
        "TRANSFER_IN",
        "TRANSFER_OUT",
        "WASTAGE",
        "ADJUSTMENT"
    ];

    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;

    public StockMovementsController(SiteTrackDbContext context, IProjectScopeService projectScopeService)
    {
        _context = context;
        _projectScopeService = projectScopeService;
    }

    private int GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [HttpGet]
    public async Task<IActionResult> Index(
        int? projectId,
        int? materialId,
        string? movementType,
        DateTime? fromDate,
        DateTime? toDate,
        string? search)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var accessibleIds = await _projectScopeService.GetAccessibleProjectIdsAsync(userId, isAdmin);

        var query = _context.MaterialStockMovements
            .AsNoTracking()
            .Where(m => accessibleIds.Contains(m.ProjectId));

        if (projectId.HasValue && projectId.Value > 0)
        {
            if (!accessibleIds.Contains(projectId.Value))
            {
                return Forbid();
            }

            query = query.Where(m => m.ProjectId == projectId.Value);
        }

        if (materialId.HasValue && materialId.Value > 0)
        {
            query = query.Where(m => m.MaterialId == materialId.Value);
        }

        if (!string.IsNullOrWhiteSpace(movementType) && AllowedMovementTypes.Contains(movementType))
        {
            query = query.Where(m => m.MovementType == movementType);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(m => m.MovementDate >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date;
            query = query.Where(m => m.MovementDate <= end);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(m =>
                (m.Description != null && m.Description.ToLower().Contains(term)) ||
                m.Material!.MaterialName.ToLower().Contains(term));
        }

        var movements = await query
            .OrderByDescending(m => m.MovementDate)
            .ThenByDescending(m => m.Id)
            .Take(250)
            .Select(m => new StockMovementListItemViewModel
            {
                Id = m.Id,
                ProjectId = m.ProjectId,
                ProjectName = m.Project != null ? m.Project.ProjectName : $"Project #{m.ProjectId}",
                MaterialId = m.MaterialId,
                MaterialName = m.Material != null ? m.Material.MaterialName : $"Material #{m.MaterialId}",
                Unit = m.Material != null ? m.Material.Unit : string.Empty,
                MovementType = m.MovementType,
                Quantity = m.Quantity,
                UnitPrice = m.UnitPrice,
                TotalPrice = m.TotalPrice,
                MovementDate = m.MovementDate,
                Description = m.Description,
                ReferenceType = m.ReferenceType,
                ReferenceId = m.ReferenceId,
                RecordedByName = m.RecordedBy != null ? m.RecordedBy.FullName : "System"
            })
            .ToListAsync();

        var projects = await _projectScopeService
            .ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin)
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = p.ProjectName })
            .ToListAsync();

        var materials = await _context.Materials
            .AsNoTracking()
            .OrderBy(m => m.MaterialName)
            .Select(m => new SelectItemOption { Id = m.Id, Label = m.MaterialName })
            .ToListAsync();

        return View(new StockMovementsIndexViewModel
        {
            ProjectId = projectId,
            MaterialId = materialId,
            MovementType = movementType,
            FromDate = fromDate,
            ToDate = toDate,
            Search = search,
            Projects = projects,
            Materials = materials,
            Movements = movements
        });
    }
}
