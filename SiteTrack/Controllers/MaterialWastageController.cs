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
[RequirePermission(PermissionCatalog.CanLogWastage)]
public class MaterialWastageController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;
    private readonly IInventoryService _inventoryService;
    private readonly IFileUploadService _fileUploadService;

    public MaterialWastageController(
        SiteTrackDbContext context,
        IProjectScopeService projectScopeService,
        IInventoryService inventoryService,
        IFileUploadService fileUploadService)
    {
        _context = context;
        _projectScopeService = projectScopeService;
        _inventoryService = inventoryService;
        _fileUploadService = fileUploadService;
    }

    private int GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private async Task PopulateDropdownsAsync(MaterialWastageFormViewModel model, int userId, bool isAdmin)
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
            .Select(m => new SelectItemOption { Id = m.Id, Label = $"{m.MaterialName} ({m.Unit})" })
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? projectId, DateTime? fromDate, DateTime? toDate, string? search)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var accessibleIds = await _projectScopeService.GetAccessibleProjectIdsAsync(userId, isAdmin);

        var query = _context.MaterialWastages
            .AsNoTracking()
            .Where(w => accessibleIds.Contains(w.ProjectId));

        if (projectId.HasValue && projectId.Value > 0)
        {
            if (!accessibleIds.Contains(projectId.Value))
            {
                return Forbid();
            }

            query = query.Where(w => w.ProjectId == projectId.Value);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(w => w.WastageDate >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date;
            query = query.Where(w => w.WastageDate <= end);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(w =>
                w.Reason.ToLower().Contains(term) ||
                w.Material!.MaterialName.ToLower().Contains(term));
        }

        var rawItems = await query
            .OrderByDescending(w => w.WastageDate)
            .ThenByDescending(w => w.Id)
            .Select(w => new
            {
                w.Id,
                w.ProjectId,
                ProjectName = w.Project != null ? w.Project.ProjectName : $"Project #{w.ProjectId}",
                w.MaterialId,
                MaterialName = w.Material != null ? w.Material.MaterialName : $"Material #{w.MaterialId}",
                Unit = w.Material != null ? w.Material.Unit : string.Empty,
                ReferencePrice = w.Material != null ? w.Material.CurrentPrice : 0m,
                w.QuantityWasted,
                w.Reason,
                w.WastageDate,
                w.EvidenceFilePath,
                RecordedByName = w.RecordedBy != null ? w.RecordedBy.FullName : "System"
            })
            .ToListAsync();

        var wastageIds = rawItems.Select(w => w.Id).ToList();
        var loggedTotals = await _context.MaterialStockMovements
            .AsNoTracking()
            .Where(m => m.ReferenceType == "wastage" && m.ReferenceId != null && wastageIds.Contains(m.ReferenceId.Value))
            .ToDictionaryAsync(m => m.ReferenceId!.Value, m => m.TotalPrice);

        var list = rawItems.Select(w => new MaterialWastageListItemViewModel
        {
            Id = w.Id,
            ProjectId = w.ProjectId,
            ProjectName = w.ProjectName,
            MaterialId = w.MaterialId,
            MaterialName = w.MaterialName,
            Unit = w.Unit,
            QuantityWasted = w.QuantityWasted,
            EstimatedLossValue = loggedTotals.TryGetValue(w.Id, out var logged)
                ? logged
                : Math.Round(w.QuantityWasted * w.ReferencePrice, 2, MidpointRounding.AwayFromZero),
            Reason = w.Reason,
            WastageDate = w.WastageDate,
            EvidenceFilePath = w.EvidenceFilePath,
            RecordedByName = w.RecordedByName
        }).ToList();

        var projects = await _projectScopeService
            .ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin)
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = p.ProjectName })
            .ToListAsync();

        return View(new MaterialWastageIndexViewModel
        {
            ProjectId = projectId,
            FromDate = fromDate,
            ToDate = toDate,
            Search = search,
            TotalLossValue = list.Sum(i => i.EstimatedLossValue),
            Projects = projects,
            Wastages = list
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var wastage = await _context.MaterialWastages
            .AsNoTracking()
            .Include(w => w.Project)
            .Include(w => w.Material)
            .Include(w => w.RecordedBy)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (wastage == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), wastage.ProjectId))
        {
            return Forbid();
        }

        var movement = await _context.MaterialStockMovements
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ReferenceType == "wastage" && m.ReferenceId == wastage.Id);

        var stockQty = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .Where(s => s.ProjectId == wastage.ProjectId && s.MaterialId == wastage.MaterialId)
            .Select(s => (decimal?)s.QuantityAvailable)
            .FirstOrDefaultAsync() ?? 0m;

        var unitSnapshot = movement?.UnitPrice ?? (wastage.Material?.CurrentPrice ?? 0m);
        var loss = movement?.TotalPrice ?? Math.Round(wastage.QuantityWasted * unitSnapshot, 2, MidpointRounding.AwayFromZero);

        return View(new MaterialWastageDetailsViewModel
        {
            Wastage = wastage,
            ProjectName = wastage.Project?.ProjectName ?? $"Project #{wastage.ProjectId}",
            MaterialName = wastage.Material?.MaterialName ?? $"Material #{wastage.MaterialId}",
            Unit = wastage.Material?.Unit ?? string.Empty,
            UnitPriceSnapshot = unitSnapshot,
            EstimatedLossValue = loss,
            RecordedByName = wastage.RecordedBy?.FullName ?? "System",
            RemainingStockQuantity = stockQty
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? projectId)
    {
        var vm = new MaterialWastageFormViewModel
        {
            ProjectId = projectId ?? 0,
            WastageDate = DateTime.UtcNow.Date
        };
        await PopulateDropdownsAsync(vm, GetCurrentUserId(), User.IsInRole("Admin"));
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MaterialWastageFormViewModel model)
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

        string? uploadedPath = null;
        if (ModelState.IsValid && model.EvidenceFile != null && model.EvidenceFile.Length > 0)
        {
            var upload = await _fileUploadService.SaveEvidenceFileAsync(model.EvidenceFile, "wastage", allowPdf: true);
            if (!upload.Success)
            {
                ModelState.AddModelError(nameof(model.EvidenceFile), upload.ErrorMessage ?? "Invalid evidence file.");
            }
            else
            {
                uploadedPath = upload.RelativePath;
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        var result = await _inventoryService.RecordWastageAsync(
            new WastageInput(
                model.ProjectId,
                model.MaterialId,
                model.QuantityWasted,
                model.WastageDate,
                model.Reason,
                uploadedPath),
            userId);

        if (!result.Success)
        {
            ModelState.AddModelError(nameof(model.QuantityWasted), result.ErrorMessage ?? "Could not log wastage.");
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        TempData["Success"] = "Material wastage logged, deducted from site stock, and recorded in audit ledger.";
        return RedirectToAction(nameof(Details), new { id = result.EntityId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var wastage = await _context.MaterialWastages
            .AsNoTracking()
            .Include(w => w.Project)
            .Include(w => w.Material)
            .Include(w => w.RecordedBy)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (wastage == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), wastage.ProjectId))
        {
            return Forbid();
        }

        return View(new MaterialWastageDetailsViewModel
        {
            Wastage = wastage,
            ProjectName = wastage.Project?.ProjectName ?? $"Project #{wastage.ProjectId}",
            MaterialName = wastage.Material?.MaterialName ?? $"Material #{wastage.MaterialId}",
            Unit = wastage.Material?.Unit ?? string.Empty,
            RecordedByName = wastage.RecordedBy?.FullName ?? "System"
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var wastage = await _context.MaterialWastages
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == id);
        if (wastage == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), wastage.ProjectId))
        {
            return Forbid();
        }

        var result = await _inventoryService.DeleteWastageAsync(id, userId);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage ?? "Could not delete wastage record.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = "Wastage entry reversed back into site stock and soft-deleted.";
        return RedirectToAction(nameof(Index));
    }
}
