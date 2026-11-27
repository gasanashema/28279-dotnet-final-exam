using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;
using SiteTrack.Security;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

[Authorize]
[RequirePermission(PermissionCatalog.CanManageCatalog)]
public class MaterialsController : Controller
{
    private static readonly string[] AllowedStatuses = ["Active", "Inactive"];

    private readonly SiteTrackDbContext _context;
    private readonly IAuditService _auditService;

    public MaterialsController(SiteTrackDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    private int? GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private async Task<List<CategorySelectOption>> LoadCategoriesAsync()
    {
        return await _context.MaterialCategories
            .AsNoTracking()
            .OrderBy(c => c.CategoryName)
            .Select(c => new CategorySelectOption
            {
                Id = c.Id,
                CategoryName = c.CategoryName
            })
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? categoryId, string? status)
    {
        var query = _context.Materials
            .AsNoTracking()
            .Include(m => m.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(m =>
                m.MaterialName.ToLower().Contains(term) ||
                m.Unit.ToLower().Contains(term));
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(m => m.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && AllowedStatuses.Contains(status))
        {
            query = query.Where(m => m.Status == status);
        }

        var materials = await query
            .OrderBy(m => m.Category!.CategoryName)
            .ThenBy(m => m.MaterialName)
            .Select(m => new MaterialListItemViewModel
            {
                Id = m.Id,
                CategoryId = m.CategoryId,
                CategoryName = m.Category != null ? m.Category.CategoryName : "Uncategorized",
                MaterialName = m.MaterialName,
                Unit = m.Unit,
                CurrentPrice = m.CurrentPrice,
                Status = m.Status,
                CreatedAt = m.CreatedAt
            })
            .ToListAsync();

        return View(new MaterialsIndexViewModel
        {
            Search = search,
            CategoryId = categoryId,
            Status = status,
            Categories = await LoadCategoriesAsync(),
            Materials = materials
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var material = await _context.Materials
            .AsNoTracking()
            .Include(m => m.Category)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (material == null)
        {
            return NotFound();
        }

        var purchasesCount = await _context.MaterialPurchases.CountAsync(p => p.MaterialId == id);
        var usagesCount = await _context.MaterialUsages.CountAsync(u => u.MaterialId == id);

        var projectStocks = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .Where(s => s.MaterialId == id && s.Project != null && !s.Project.IsDeleted)
            .OrderBy(s => s.Project!.ProjectName)
            .Select(s => new MaterialProjectStockRowViewModel
            {
                ProjectId = s.ProjectId,
                ProjectName = s.Project!.ProjectName,
                QuantityAvailable = s.QuantityAvailable,
                MinimumQuantity = s.MinimumQuantity,
                AverageUnitPrice = s.AverageUnitPrice
            })
            .ToListAsync();

        return View(new MaterialDetailsViewModel
        {
            Material = material,
            CategoryName = material.Category?.CategoryName ?? "Uncategorized",
            PurchasesCount = purchasesCount,
            UsagesCount = usagesCount,
            TotalStockQuantity = projectStocks.Sum(s => s.QuantityAvailable),
            ProjectStocks = projectStocks
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View(new MaterialFormViewModel
        {
            Status = "Active",
            Categories = await LoadCategoriesAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MaterialFormViewModel model)
    {
        var categoryExists = await _context.MaterialCategories.AnyAsync(c => c.Id == model.CategoryId);
        if (!categoryExists)
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Select a valid material category.");
        }

        if (!AllowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Select a valid status.");
        }

        var cleanedName = model.MaterialName.Trim();
        var duplicate = await _context.Materials.AnyAsync(m =>
            m.CategoryId == model.CategoryId &&
            m.MaterialName.ToLower() == cleanedName.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.MaterialName), "This material already exists in the selected category.");
        }

        if (!ModelState.IsValid)
        {
            model.Categories = await LoadCategoriesAsync();
            return View(model);
        }

        var material = new Material
        {
            CategoryId = model.CategoryId,
            MaterialName = cleanedName,
            Unit = model.Unit.Trim(),
            CurrentPrice = model.CurrentPrice,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            Status = model.Status
        };

        _context.Materials.Add(material);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Create",
            "Material",
            material.Id,
            $"Created material '{material.MaterialName}' ({material.Unit}, Price: {material.CurrentPrice:N2}).");

        TempData["Success"] = $"Material '{material.MaterialName}' created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var material = await _context.Materials
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);
        if (material == null)
        {
            return NotFound();
        }

        return View(new MaterialFormViewModel
        {
            Id = material.Id,
            CategoryId = material.CategoryId,
            MaterialName = material.MaterialName,
            Unit = material.Unit,
            CurrentPrice = material.CurrentPrice,
            Description = material.Description,
            Status = material.Status,
            Categories = await LoadCategoriesAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MaterialFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var material = await _context.Materials.FirstOrDefaultAsync(m => m.Id == id);
        if (material == null)
        {
            return NotFound();
        }

        if (!await _context.MaterialCategories.AnyAsync(c => c.Id == model.CategoryId))
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Select a valid material category.");
        }

        if (!AllowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Select a valid status.");
        }

        var cleanedName = model.MaterialName.Trim();
        var duplicate = await _context.Materials.AnyAsync(m =>
            m.Id != id &&
            m.CategoryId == model.CategoryId &&
            m.MaterialName.ToLower() == cleanedName.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.MaterialName), "Another material with this name already exists in the category.");
        }

        if (!ModelState.IsValid)
        {
            model.Categories = await LoadCategoriesAsync();
            return View(model);
        }

        material.CategoryId = model.CategoryId;
        material.MaterialName = cleanedName;
        material.Unit = model.Unit.Trim();
        material.CurrentPrice = model.CurrentPrice;
        material.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        material.Status = model.Status;

        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Update",
            "Material",
            material.Id,
            $"Updated material '{material.MaterialName}' ({material.Unit}, Price: {material.CurrentPrice:N2}, {material.Status}).");

        TempData["Success"] = $"Material '{material.MaterialName}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var material = await _context.Materials.FirstOrDefaultAsync(m => m.Id == id);
        if (material == null)
        {
            return NotFound();
        }

        material.Status = material.Status == "Active" ? "Inactive" : "Active";
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "ToggleStatus",
            "Material",
            material.Id,
            $"Changed material '{material.MaterialName}' status to '{material.Status}'.");

        TempData["Success"] = $"Material '{material.MaterialName}' is now {material.Status}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var material = await _context.Materials
            .AsNoTracking()
            .Include(m => m.Category)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (material == null)
        {
            return NotFound();
        }

        return View(new MaterialDeleteViewModel
        {
            Material = material,
            CategoryName = material.Category?.CategoryName ?? "Uncategorized",
            PurchasesCount = await _context.MaterialPurchases.CountAsync(p => p.MaterialId == id),
            UsagesCount = await _context.MaterialUsages.CountAsync(u => u.MaterialId == id)
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var material = await _context.Materials
            .Include(m => m.Category)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (material == null)
        {
            return NotFound();
        }

        var purchasesCount = await _context.MaterialPurchases.CountAsync(p => p.MaterialId == id);
        var usagesCount = await _context.MaterialUsages.CountAsync(u => u.MaterialId == id);

        if (purchasesCount > 0 || usagesCount > 0)
        {
            var error = $"Cannot delete material '{material.MaterialName}' because it has {purchasesCount} purchase record(s) and {usagesCount} usage record(s).";
            ModelState.AddModelError(string.Empty, error);
            TempData["Error"] = error;
            return View("Delete", new MaterialDeleteViewModel
            {
                Material = material,
                CategoryName = material.Category?.CategoryName ?? "Uncategorized",
                PurchasesCount = purchasesCount,
                UsagesCount = usagesCount
            });
        }

        _context.SoftDelete(material, GetCurrentUserId());
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Delete",
            "Material",
            material.Id,
            $"Soft-deleted material '{material.MaterialName}'.");

        TempData["Success"] = $"Material '{material.MaterialName}' removed.";
        return RedirectToAction(nameof(Index));
    }
}
