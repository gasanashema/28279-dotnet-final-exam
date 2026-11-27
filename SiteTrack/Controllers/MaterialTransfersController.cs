using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Security;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

[Authorize]
[RequirePermission(PermissionCatalog.CanTransferMaterials)]
public class MaterialTransfersController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;
    private readonly IInventoryService _inventoryService;

    public MaterialTransfersController(
        SiteTrackDbContext context,
        IProjectScopeService projectScopeService,
        IInventoryService inventoryService)
    {
        _context = context;
        _projectScopeService = projectScopeService;
        _inventoryService = inventoryService;
    }

    private int GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private async Task PopulateDropdownsAsync(MaterialTransferFormViewModel model, int userId, bool isAdmin)
    {
        model.SourceProjects = await _projectScopeService
            .ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin)
            .Where(p => p.Status != "Cancelled")
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = $"{p.ProjectName} ({p.Location})" })
            .ToListAsync();

        model.DestinationProjects = await _context.Projects
            .AsNoTracking()
            .Where(p => p.Status != "Cancelled")
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = $"{p.ProjectName} ({p.Location})" })
            .ToListAsync();

        model.Materials = await _context.Materials
            .AsNoTracking()
            .Where(m => m.Status == "Active")
            .OrderBy(m => m.MaterialName)
            .Select(m => new SelectItemOption { Id = m.Id, Label = $"{m.MaterialName} ({m.Unit})" })
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? projectId, DateTime? fromDate, DateTime? toDate, string? search)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var accessibleIds = await _projectScopeService.GetAccessibleProjectIdsAsync(userId, isAdmin);

        var query = _context.MaterialTransfers
            .AsNoTracking()
            .Where(t => accessibleIds.Contains(t.SourceProjectId) || accessibleIds.Contains(t.DestinationProjectId));

        if (projectId.HasValue && projectId.Value > 0)
        {
            if (!accessibleIds.Contains(projectId.Value))
            {
                return Forbid();
            }

            query = query.Where(t => t.SourceProjectId == projectId.Value || t.DestinationProjectId == projectId.Value);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(t => t.TransferDate >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date;
            query = query.Where(t => t.TransferDate <= end);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(t =>
                t.Material!.MaterialName.ToLower().Contains(term) ||
                t.SourceProject!.ProjectName.ToLower().Contains(term) ||
                t.DestinationProject!.ProjectName.ToLower().Contains(term) ||
                (t.Notes != null && t.Notes.ToLower().Contains(term)));
        }

        var transfers = await query
            .OrderByDescending(t => t.TransferDate)
            .ThenByDescending(t => t.Id)
            .Select(t => new MaterialTransferListItemViewModel
            {
                Id = t.Id,
                SourceProjectName = t.SourceProject != null ? t.SourceProject.ProjectName : $"Project #{t.SourceProjectId}",
                DestinationProjectName = t.DestinationProject != null ? t.DestinationProject.ProjectName : $"Project #{t.DestinationProjectId}",
                MaterialName = t.Material != null ? t.Material.MaterialName : $"Material #{t.MaterialId}",
                Unit = t.Material != null ? t.Material.Unit : string.Empty,
                Quantity = t.Quantity,
                UnitPriceSnapshot = t.UnitPriceSnapshot,
                TotalValue = Math.Round(t.Quantity * t.UnitPriceSnapshot, 2, MidpointRounding.AwayFromZero),
                TransferDate = t.TransferDate,
                RecordedByName = t.RecordedBy != null ? t.RecordedBy.FullName : "System"
            })
            .ToListAsync();

        var projects = await _projectScopeService
            .ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin)
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = p.ProjectName })
            .ToListAsync();

        return View(new MaterialTransfersIndexViewModel
        {
            ProjectId = projectId,
            FromDate = fromDate,
            ToDate = toDate,
            Search = search,
            Projects = projects,
            Transfers = transfers
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var transfer = await _context.MaterialTransfers
            .AsNoTracking()
            .Include(t => t.SourceProject)
            .Include(t => t.DestinationProject)
            .Include(t => t.Material)
            .Include(t => t.RecordedBy)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (transfer == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var hasAccess =
            await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, transfer.SourceProjectId) ||
            await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, transfer.DestinationProjectId);

        if (!hasAccess)
        {
            return Forbid();
        }

        var sourceRemaining = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .Where(s => s.ProjectId == transfer.SourceProjectId && s.MaterialId == transfer.MaterialId)
            .Select(s => (decimal?)s.QuantityAvailable)
            .FirstOrDefaultAsync() ?? 0m;

        var destNewQty = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .Where(s => s.ProjectId == transfer.DestinationProjectId && s.MaterialId == transfer.MaterialId)
            .Select(s => (decimal?)s.QuantityAvailable)
            .FirstOrDefaultAsync() ?? 0m;

        return View(new MaterialTransferDetailsViewModel
        {
            Transfer = transfer,
            SourceProjectName = transfer.SourceProject?.ProjectName ?? $"Project #{transfer.SourceProjectId}",
            DestinationProjectName = transfer.DestinationProject?.ProjectName ?? $"Project #{transfer.DestinationProjectId}",
            MaterialName = transfer.Material?.MaterialName ?? $"Material #{transfer.MaterialId}",
            Unit = transfer.Material?.Unit ?? string.Empty,
            RecordedByName = transfer.RecordedBy?.FullName ?? "System",
            SourceRemainingQuantity = sourceRemaining,
            DestinationNewQuantity = destNewQty
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? sourceProjectId)
    {
        var vm = new MaterialTransferFormViewModel
        {
            SourceProjectId = sourceProjectId ?? 0,
            TransferDate = DateTime.UtcNow.Date
        };
        await PopulateDropdownsAsync(vm, GetCurrentUserId(), User.IsInRole("Admin"));
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MaterialTransferFormViewModel model)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        if (model.SourceProjectId <= 0 || !await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, model.SourceProjectId))
        {
            if (model.SourceProjectId > 0 && !isAdmin)
            {
                return Forbid();
            }

            ModelState.AddModelError(nameof(model.SourceProjectId), "Select an accessible source project.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        var result = await _inventoryService.TransferMaterialAsync(
            new TransferInput(
                model.SourceProjectId,
                model.DestinationProjectId,
                model.MaterialId,
                model.Quantity,
                model.TransferDate,
                model.Notes),
            userId);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not transfer material.");
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        TempData["Success"] = "Inter-project material transfer completed atomically with paired TRANSFER_OUT and TRANSFER_IN ledger movements.";
        return RedirectToAction(nameof(Details), new { id = result.EntityId });
    }
}
