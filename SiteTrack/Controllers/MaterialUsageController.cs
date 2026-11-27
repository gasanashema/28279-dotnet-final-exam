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
[RequirePermission(PermissionCatalog.CanRecordUsage)]
public class MaterialUsageController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;
    private readonly IInventoryService _inventoryService;

    public MaterialUsageController(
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

    private async Task PopulateDropdownsAsync(MaterialUsageFormViewModel model, int userId, bool isAdmin)
    {
        model.Projects = await _projectScopeService
            .ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin)
            .Where(p => p.Status != "Cancelled")
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = $"{p.ProjectName} ({p.Location})" })
            .ToListAsync();

        model.Materials = await _context.Materials
            .AsNoTracking()
            .Where(m => m.Status == "Active")
            .OrderBy(m => m.MaterialName)
            .Select(m => new SelectItemOption
            {
                Id = m.Id,
                Label = $"{m.MaterialName} ({m.Unit})"
            })
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? projectId, DateTime? fromDate, DateTime? toDate, string? search)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var accessibleIds = await _projectScopeService.GetAccessibleProjectIdsAsync(userId, isAdmin);
        var query = _context.MaterialUsages
            .AsNoTracking()
            .Where(u => accessibleIds.Contains(u.ProjectId));

        if (projectId.HasValue && projectId.Value > 0)
        {
            if (!accessibleIds.Contains(projectId.Value))
            {
                return Forbid();
            }

            query = query.Where(u => u.ProjectId == projectId.Value);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(u => u.UsageDate >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date;
            query = query.Where(u => u.UsageDate <= end);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u =>
                u.ActivityDescription.ToLower().Contains(term) ||
                u.Material!.MaterialName.ToLower().Contains(term));
        }

        var items = await query
            .OrderByDescending(u => u.UsageDate)
            .ThenByDescending(u => u.Id)
            .Select(u => new MaterialUsageListItemViewModel
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                ProjectName = u.Project != null ? u.Project.ProjectName : $"Project #{u.ProjectId}",
                MaterialId = u.MaterialId,
                MaterialName = u.Material != null ? u.Material.MaterialName : $"Material #{u.MaterialId}",
                Unit = u.Material != null ? u.Material.Unit : string.Empty,
                QuantityUsed = u.QuantityUsed,
                UnitPrice = u.UnitPrice,
                TotalCost = u.TotalCost,
                UsageDate = u.UsageDate,
                ActivityDescription = u.ActivityDescription,
                RecordedByName = u.RecordedBy != null ? u.RecordedBy.FullName : "System"
            })
            .ToListAsync();

        var projects = await _projectScopeService
            .ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin)
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = p.ProjectName })
            .ToListAsync();

        return View(new MaterialUsageIndexViewModel
        {
            ProjectId = projectId,
            FromDate = fromDate,
            ToDate = toDate,
            Search = search,
            TotalFilteredCost = items.Sum(i => i.TotalCost),
            Projects = projects,
            Usages = items
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var usage = await _context.MaterialUsages
            .AsNoTracking()
            .Include(u => u.Project)
            .Include(u => u.Material)
            .Include(u => u.RecordedBy)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (usage == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), usage.ProjectId))
        {
            return Forbid();
        }

        var stockQty = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .Where(s => s.ProjectId == usage.ProjectId && s.MaterialId == usage.MaterialId)
            .Select(s => (decimal?)s.QuantityAvailable)
            .FirstOrDefaultAsync() ?? 0m;

        return View(new MaterialUsageDetailsViewModel
        {
            Usage = usage,
            ProjectName = usage.Project?.ProjectName ?? $"Project #{usage.ProjectId}",
            MaterialName = usage.Material?.MaterialName ?? $"Material #{usage.MaterialId}",
            Unit = usage.Material?.Unit ?? string.Empty,
            RecordedByName = usage.RecordedBy?.FullName ?? "System",
            RemainingStockQuantity = stockQty
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? projectId)
    {
        var vm = new MaterialUsageFormViewModel
        {
            ProjectId = projectId ?? 0,
            UsageDate = DateTime.UtcNow.Date
        };
        await PopulateDropdownsAsync(vm, GetCurrentUserId(), User.IsInRole("Admin"));
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MaterialUsageFormViewModel model)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        if (model.ProjectId <= 0 || !await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, model.ProjectId))
        {
            if (model.ProjectId > 0 && !isAdmin)
            {
                return Forbid();
            }

            ModelState.AddModelError(nameof(model.ProjectId), "Select an accessible project.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        var result = await _inventoryService.RecordUsageAsync(
            new UsageInput(
                model.ProjectId,
                model.MaterialId,
                model.QuantityUsed,
                model.UsageDate,
                model.ActivityDescription),
            userId);

        if (!result.Success)
        {
            ModelState.AddModelError(nameof(model.QuantityUsed), result.ErrorMessage ?? "Cannot log usage.");
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        TempData["Success"] = "Daily material usage logged and deducted from site stock.";
        return RedirectToAction(nameof(Details), new { id = result.EntityId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var usage = await _context.MaterialUsages
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);
        if (usage == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, usage.ProjectId))
        {
            return Forbid();
        }

        var vm = new MaterialUsageFormViewModel
        {
            Id = usage.Id,
            ProjectId = usage.ProjectId,
            MaterialId = usage.MaterialId,
            QuantityUsed = usage.QuantityUsed,
            UsageDate = usage.UsageDate,
            ActivityDescription = usage.ActivityDescription
        };
        await PopulateDropdownsAsync(vm, userId, isAdmin);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MaterialUsageFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existing = await _context.MaterialUsages
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);
        if (existing == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, existing.ProjectId) ||
            !await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, model.ProjectId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        var result = await _inventoryService.UpdateUsageAsync(
            id,
            new UsageInput(
                model.ProjectId,
                model.MaterialId,
                model.QuantityUsed,
                model.UsageDate,
                model.ActivityDescription),
            userId);

        if (!result.Success)
        {
            ModelState.AddModelError(nameof(model.QuantityUsed), result.ErrorMessage ?? "Cannot update usage.");
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        TempData["Success"] = "Material usage updated and site stock adjusted.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var usage = await _context.MaterialUsages
            .AsNoTracking()
            .Include(u => u.Project)
            .Include(u => u.Material)
            .Include(u => u.RecordedBy)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (usage == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), usage.ProjectId))
        {
            return Forbid();
        }

        return View(new MaterialUsageDetailsViewModel
        {
            Usage = usage,
            ProjectName = usage.Project?.ProjectName ?? $"Project #{usage.ProjectId}",
            MaterialName = usage.Material?.MaterialName ?? $"Material #{usage.MaterialId}",
            Unit = usage.Material?.Unit ?? string.Empty,
            RecordedByName = usage.RecordedBy?.FullName ?? "System"
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var usage = await _context.MaterialUsages
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);
        if (usage == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), usage.ProjectId))
        {
            return Forbid();
        }

        var result = await _inventoryService.DeleteUsageAsync(id, userId);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage ?? "Could not delete usage record.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = "Material usage reversed back into project stock and soft-deleted.";
        return RedirectToAction(nameof(Index));
    }
}
