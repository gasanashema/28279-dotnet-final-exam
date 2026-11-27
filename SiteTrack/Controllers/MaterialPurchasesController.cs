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
[RequirePermission(PermissionCatalog.CanRecordPurchases)]
public class MaterialPurchasesController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;
    private readonly IInventoryService _inventoryService;

    public MaterialPurchasesController(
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

    private async Task PopulateDropdownsAsync(MaterialPurchaseFormViewModel model, int userId, bool isAdmin)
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
                Label = $"{m.MaterialName} ({m.Unit} - Ref {m.CurrentPrice:N0} RWF)"
            })
            .ToListAsync();

        model.Suppliers = await _context.Suppliers
            .AsNoTracking()
            .Where(s => s.Status == "Active")
            .OrderBy(s => s.SupplierName)
            .Select(s => new SelectItemOption { Id = s.Id, Label = s.SupplierName })
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? projectId, DateTime? fromDate, DateTime? toDate, string? search)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var accessibleIds = await _projectScopeService.GetAccessibleProjectIdsAsync(userId, isAdmin);
        var query = _context.MaterialPurchases
            .AsNoTracking()
            .Where(mp => accessibleIds.Contains(mp.ProjectId));

        if (projectId.HasValue && projectId.Value > 0)
        {
            if (!accessibleIds.Contains(projectId.Value))
            {
                return Forbid();
            }

            query = query.Where(mp => mp.ProjectId == projectId.Value);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(mp => mp.PurchaseDate >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date;
            query = query.Where(mp => mp.PurchaseDate <= end);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(mp =>
                mp.SupplierName.ToLower().Contains(term) ||
                mp.Material!.MaterialName.ToLower().Contains(term));
        }

        var items = await query
            .OrderByDescending(mp => mp.PurchaseDate)
            .ThenByDescending(mp => mp.Id)
            .Select(mp => new MaterialPurchaseListItemViewModel
            {
                Id = mp.Id,
                ProjectId = mp.ProjectId,
                ProjectName = mp.Project != null ? mp.Project.ProjectName : $"Project #{mp.ProjectId}",
                MaterialId = mp.MaterialId,
                MaterialName = mp.Material != null ? mp.Material.MaterialName : $"Material #{mp.MaterialId}",
                Unit = mp.Material != null ? mp.Material.Unit : string.Empty,
                SupplierName = mp.SupplierName,
                Quantity = mp.Quantity,
                UnitPrice = mp.UnitPrice,
                TotalPrice = mp.TotalPrice,
                PurchaseDate = mp.PurchaseDate,
                RecordedByName = mp.RecordedBy != null ? mp.RecordedBy.FullName : "System"
            })
            .ToListAsync();

        var projects = await _projectScopeService
            .ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin)
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = p.ProjectName })
            .ToListAsync();

        return View(new MaterialPurchasesIndexViewModel
        {
            ProjectId = projectId,
            FromDate = fromDate,
            ToDate = toDate,
            Search = search,
            TotalFilteredValue = items.Sum(i => i.TotalPrice),
            Projects = projects,
            Purchases = items
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var purchase = await _context.MaterialPurchases
            .AsNoTracking()
            .Include(mp => mp.Project)
            .Include(mp => mp.Material)
            .Include(mp => mp.RecordedBy)
            .FirstOrDefaultAsync(mp => mp.Id == id);
        if (purchase == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), purchase.ProjectId))
        {
            return Forbid();
        }

        var stock = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ProjectId == purchase.ProjectId && s.MaterialId == purchase.MaterialId);

        return View(new MaterialPurchaseDetailsViewModel
        {
            Purchase = purchase,
            ProjectName = purchase.Project?.ProjectName ?? $"Project #{purchase.ProjectId}",
            MaterialName = purchase.Material?.MaterialName ?? $"Material #{purchase.MaterialId}",
            Unit = purchase.Material?.Unit ?? string.Empty,
            RecordedByName = purchase.RecordedBy?.FullName ?? "System",
            CurrentStockQuantity = stock?.QuantityAvailable ?? 0m,
            CurrentAverageUnitPrice = stock?.AverageUnitPrice ?? 0m
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? projectId)
    {
        var vm = new MaterialPurchaseFormViewModel
        {
            ProjectId = projectId ?? 0,
            PurchaseDate = DateTime.UtcNow.Date
        };
        await PopulateDropdownsAsync(vm, GetCurrentUserId(), User.IsInRole("Admin"));
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MaterialPurchaseFormViewModel model)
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

        if (!await _context.Materials.AnyAsync(m => m.Id == model.MaterialId))
        {
            ModelState.AddModelError(nameof(model.MaterialId), "Select a valid construction material.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        var result = await _inventoryService.RecordPurchaseAsync(
            new PurchaseInput(
                model.ProjectId,
                model.MaterialId,
                model.SupplierId,
                model.SupplierName,
                model.Quantity,
                model.UnitPrice,
                model.PurchaseDate),
            userId);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not record purchase.");
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        TempData["Success"] = "Material purchase recorded, project stock updated, and weighted average price recalculated.";
        return RedirectToAction(nameof(Details), new { id = result.EntityId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var purchase = await _context.MaterialPurchases
            .AsNoTracking()
            .FirstOrDefaultAsync(mp => mp.Id == id);
        if (purchase == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, purchase.ProjectId))
        {
            return Forbid();
        }

        var vm = new MaterialPurchaseFormViewModel
        {
            Id = purchase.Id,
            ProjectId = purchase.ProjectId,
            MaterialId = purchase.MaterialId,
            SupplierId = purchase.SupplierId,
            SupplierName = purchase.SupplierName,
            Quantity = purchase.Quantity,
            UnitPrice = purchase.UnitPrice,
            PurchaseDate = purchase.PurchaseDate
        };
        await PopulateDropdownsAsync(vm, userId, isAdmin);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MaterialPurchaseFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existing = await _context.MaterialPurchases
            .AsNoTracking()
            .FirstOrDefaultAsync(mp => mp.Id == id);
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

        var result = await _inventoryService.UpdatePurchaseAsync(
            id,
            new PurchaseInput(
                model.ProjectId,
                model.MaterialId,
                model.SupplierId,
                model.SupplierName,
                model.Quantity,
                model.UnitPrice,
                model.PurchaseDate),
            userId);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not update purchase.");
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        TempData["Success"] = "Purchase updated and project stock / weighted average price recalculated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var purchase = await _context.MaterialPurchases
            .AsNoTracking()
            .Include(mp => mp.Project)
            .Include(mp => mp.Material)
            .FirstOrDefaultAsync(mp => mp.Id == id);
        if (purchase == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), purchase.ProjectId))
        {
            return Forbid();
        }

        var stock = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ProjectId == purchase.ProjectId && s.MaterialId == purchase.MaterialId);

        return View(new MaterialPurchaseDeleteViewModel
        {
            Purchase = purchase,
            ProjectName = purchase.Project?.ProjectName ?? $"Project #{purchase.ProjectId}",
            MaterialName = purchase.Material?.MaterialName ?? $"Material #{purchase.MaterialId}",
            Unit = purchase.Material?.Unit ?? string.Empty,
            CurrentStockQuantity = stock?.QuantityAvailable ?? 0m
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var purchase = await _context.MaterialPurchases
            .AsNoTracking()
            .Include(mp => mp.Project)
            .Include(mp => mp.Material)
            .FirstOrDefaultAsync(mp => mp.Id == id);
        if (purchase == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), purchase.ProjectId))
        {
            return Forbid();
        }

        var result = await _inventoryService.DeletePurchaseAsync(id, userId);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Cannot delete purchase.");
            TempData["Error"] = result.ErrorMessage;
            var stock = await _context.ProjectMaterialStocks
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.ProjectId == purchase.ProjectId && s.MaterialId == purchase.MaterialId);

            return View("Delete", new MaterialPurchaseDeleteViewModel
            {
                Purchase = purchase,
                ProjectName = purchase.Project?.ProjectName ?? $"Project #{purchase.ProjectId}",
                MaterialName = purchase.Material?.MaterialName ?? $"Material #{purchase.MaterialId}",
                Unit = purchase.Material?.Unit ?? string.Empty,
                CurrentStockQuantity = stock?.QuantityAvailable ?? 0m
            });
        }

        TempData["Success"] = "Purchase reversed cleanly from project stock and soft-deleted.";
        return RedirectToAction(nameof(Index));
    }
}
