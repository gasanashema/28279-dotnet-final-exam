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
public class ProjectStockController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;
    private readonly IInventoryService _inventoryService;
    private readonly IPermissionService _permissionService;

    public ProjectStockController(
        SiteTrackDbContext context,
        IProjectScopeService projectScopeService,
        IInventoryService inventoryService,
        IPermissionService? permissionService = null)
    {
        _context = context;
        _projectScopeService = projectScopeService;
        _inventoryService = inventoryService;
        _permissionService = permissionService ?? new PermissionService(context, new AuditService(context));
    }

    private int GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private string GetCurrentRole()
        => User.FindFirstValue(ClaimTypes.Role) ?? "SiteManager";

    [HttpGet]
    public async Task<IActionResult> Index(int? projectId, bool needsReorder = false, string? search = null)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var accessibleIds = await _projectScopeService.GetAccessibleProjectIdsAsync(userId, isAdmin);
        var query = _context.ProjectMaterialStocks
            .AsNoTracking()
            .Where(s => accessibleIds.Contains(s.ProjectId));

        if (projectId.HasValue && projectId.Value > 0)
        {
            if (!accessibleIds.Contains(projectId.Value))
            {
                return Forbid();
            }

            query = query.Where(s => s.ProjectId == projectId.Value);
        }

        if (needsReorder)
        {
            query = query.Where(s => s.QuantityAvailable < s.MinimumQuantity);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(s =>
                s.Material!.MaterialName.ToLower().Contains(term) ||
                s.Project!.ProjectName.ToLower().Contains(term));
        }

        var items = await query
            .OrderBy(s => s.QuantityAvailable < s.MinimumQuantity ? 0 : 1)
            .ThenBy(s => s.Project!.ProjectName)
            .ThenBy(s => s.Material!.MaterialName)
            .Select(s => new ProjectStockItemViewModel
            {
                StockId = s.Id,
                ProjectId = s.ProjectId,
                ProjectName = s.Project != null ? s.Project.ProjectName : $"Project #{s.ProjectId}",
                MaterialId = s.MaterialId,
                MaterialName = s.Material != null ? s.Material.MaterialName : $"Material #{s.MaterialId}",
                CategoryName = s.Material != null && s.Material.Category != null ? s.Material.Category.CategoryName : "General",
                Unit = s.Material != null ? s.Material.Unit : string.Empty,
                QuantityAvailable = s.QuantityAvailable,
                MinimumQuantity = s.MinimumQuantity,
                AverageUnitPrice = s.AverageUnitPrice,
                StockValue = Math.Round(s.QuantityAvailable * s.AverageUnitPrice, 2, MidpointRounding.AwayFromZero)
            })
            .ToListAsync();

        var projects = await _projectScopeService
            .ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin)
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = p.ProjectName })
            .ToListAsync();

        var canAdjust = userId > 0 && await _permissionService.HasPermissionAsync(
            userId,
            GetCurrentRole(),
            PermissionCatalog.CanAdjustStock);

        return View(new ProjectStockIndexViewModel
        {
            ProjectId = projectId,
            NeedsReorder = needsReorder,
            Search = search,
            CanAdjustStock = canAdjust,
            TotalItemsCount = items.Count,
            LowStockCount = items.Count(i => i.IsLowStock),
            TotalInventoryValue = items.Sum(i => i.StockValue),
            Projects = projects,
            Items = items
        });
    }

    [HttpGet]
    public async Task<IActionResult> EditThreshold(int id)
    {
        var stock = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .Include(s => s.Project)
            .Include(s => s.Material)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (stock == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), stock.ProjectId))
        {
            return Forbid();
        }

        return View(new EditThresholdViewModel
        {
            StockId = stock.Id,
            ProjectName = stock.Project?.ProjectName ?? $"Project #{stock.ProjectId}",
            MaterialName = stock.Material?.MaterialName ?? $"Material #{stock.MaterialId}",
            Unit = stock.Material?.Unit ?? string.Empty,
            QuantityAvailable = stock.QuantityAvailable,
            MinimumQuantity = stock.MinimumQuantity
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditThreshold(int id, EditThresholdViewModel model)
    {
        if (id != model.StockId)
        {
            return BadRequest();
        }

        var stock = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .Include(s => s.Project)
            .Include(s => s.Material)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (stock == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), stock.ProjectId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.ProjectName = stock.Project?.ProjectName ?? $"Project #{stock.ProjectId}";
            model.MaterialName = stock.Material?.MaterialName ?? $"Material #{stock.MaterialId}";
            model.Unit = stock.Material?.Unit ?? string.Empty;
            model.QuantityAvailable = stock.QuantityAvailable;
            return View(model);
        }

        var result = await _inventoryService.UpdateMinimumThresholdAsync(id, model.MinimumQuantity, userId);
        if (!result.Success)
        {
            ModelState.AddModelError(nameof(model.MinimumQuantity), result.ErrorMessage ?? "Invalid threshold.");
            model.ProjectName = stock.Project?.ProjectName ?? $"Project #{stock.ProjectId}";
            model.MaterialName = stock.Material?.MaterialName ?? $"Material #{stock.MaterialId}";
            model.Unit = stock.Material?.Unit ?? string.Empty;
            model.QuantityAvailable = stock.QuantityAvailable;
            return View(model);
        }

        TempData["Success"] = $"Updated minimum reorder threshold to {model.MinimumQuantity:N2}.";
        return RedirectToAction(nameof(Index), new { projectId = stock.ProjectId });
    }

    [HttpGet]
    [RequirePermission(PermissionCatalog.CanAdjustStock)]
    public async Task<IActionResult> AdjustStock(int id)
    {
        var stock = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .Include(s => s.Project)
            .Include(s => s.Material)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (stock == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), stock.ProjectId))
        {
            return Forbid();
        }

        return View(new AdjustStockViewModel
        {
            StockId = stock.Id,
            ProjectName = stock.Project?.ProjectName ?? $"Project #{stock.ProjectId}",
            MaterialName = stock.Material?.MaterialName ?? $"Material #{stock.MaterialId}",
            Unit = stock.Material?.Unit ?? string.Empty,
            CurrentQuantity = stock.QuantityAvailable,
            AverageUnitPrice = stock.AverageUnitPrice
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCatalog.CanAdjustStock)]
    public async Task<IActionResult> AdjustStock(int id, AdjustStockViewModel model)
    {
        if (id != model.StockId)
        {
            return BadRequest();
        }

        var stock = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .Include(s => s.Project)
            .Include(s => s.Material)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (stock == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), stock.ProjectId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.ProjectName = stock.Project?.ProjectName ?? $"Project #{stock.ProjectId}";
            model.MaterialName = stock.Material?.MaterialName ?? $"Material #{stock.MaterialId}";
            model.Unit = stock.Material?.Unit ?? string.Empty;
            model.CurrentQuantity = stock.QuantityAvailable;
            model.AverageUnitPrice = stock.AverageUnitPrice;
            return View(model);
        }

        var result = await _inventoryService.AdjustStockAsync(id, model.QuantityDelta, model.Reason, userId);
        if (!result.Success)
        {
            ModelState.AddModelError(nameof(model.QuantityDelta), result.ErrorMessage ?? "Adjustment failed.");
            model.ProjectName = stock.Project?.ProjectName ?? $"Project #{stock.ProjectId}";
            model.MaterialName = stock.Material?.MaterialName ?? $"Material #{stock.MaterialId}";
            model.Unit = stock.Material?.Unit ?? string.Empty;
            model.CurrentQuantity = stock.QuantityAvailable;
            model.AverageUnitPrice = stock.AverageUnitPrice;
            return View(model);
        }

        TempData["Success"] = "Stock quantity adjusted and recorded in the movement ledger.";
        return RedirectToAction(nameof(Index), new { projectId = stock.ProjectId });
    }
}
