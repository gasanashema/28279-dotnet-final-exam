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
public class MaterialCategoriesController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IAuditService _auditService;

    public MaterialCategoriesController(SiteTrackDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    private int? GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.MaterialCategories.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.CategoryName.ToLower().Contains(term) ||
                (c.Description != null && c.Description.ToLower().Contains(term)));
        }

        var categories = await query
            .OrderBy(c => c.CategoryName)
            .Select(c => new
            {
                c.Id,
                c.CategoryName,
                c.Description,
                c.CreatedAt
            })
            .ToListAsync();

        var materialCounts = await _context.Materials
            .AsNoTracking()
            .GroupBy(m => m.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

        return View(new MaterialCategoryIndexViewModel
        {
            Search = search,
            Categories = categories.Select(c => new MaterialCategoryListItemViewModel
            {
                Id = c.Id,
                CategoryName = c.CategoryName,
                Description = c.Description,
                MaterialsCount = materialCounts.GetValueOrDefault(c.Id),
                CreatedAt = c.CreatedAt
            }).ToList()
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new MaterialCategoryFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MaterialCategoryFormViewModel model)
    {
        var cleanedName = model.CategoryName.Trim();
        var duplicate = await _context.MaterialCategories
            .AnyAsync(c => c.CategoryName.ToLower() == cleanedName.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.CategoryName), "A material category with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var category = new MaterialCategory
        {
            CategoryName = cleanedName,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim()
        };

        _context.MaterialCategories.Add(category);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Create",
            "MaterialCategory",
            category.Id,
            $"Created material category '{category.CategoryName}'.");

        TempData["Success"] = $"Category '{category.CategoryName}' created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _context.MaterialCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
        if (category == null)
        {
            return NotFound();
        }

        return View(new MaterialCategoryFormViewModel
        {
            Id = category.Id,
            CategoryName = category.CategoryName,
            Description = category.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MaterialCategoryFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var category = await _context.MaterialCategories.FirstOrDefaultAsync(c => c.Id == id);
        if (category == null)
        {
            return NotFound();
        }

        var cleanedName = model.CategoryName.Trim();
        var duplicate = await _context.MaterialCategories
            .AnyAsync(c => c.Id != id && c.CategoryName.ToLower() == cleanedName.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.CategoryName), "Another material category already uses this name.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        category.CategoryName = cleanedName;
        category.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Update",
            "MaterialCategory",
            category.Id,
            $"Updated material category '{category.CategoryName}'.");

        TempData["Success"] = $"Category '{category.CategoryName}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _context.MaterialCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
        if (category == null)
        {
            return NotFound();
        }

        var linkedCount = await _context.Materials.CountAsync(m => m.CategoryId == id);
        return View(new MaterialCategoryDeleteViewModel
        {
            Category = category,
            LinkedMaterialsCount = linkedCount
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await _context.MaterialCategories.FirstOrDefaultAsync(c => c.Id == id);
        if (category == null)
        {
            return NotFound();
        }

        var linkedCount = await _context.Materials.CountAsync(m => m.CategoryId == id);
        if (linkedCount > 0)
        {
            var error = $"Cannot delete category '{category.CategoryName}' because {linkedCount} active material(s) are linked to it.";
            ModelState.AddModelError(string.Empty, error);
            TempData["Error"] = error;
            return View("Delete", new MaterialCategoryDeleteViewModel
            {
                Category = category,
                LinkedMaterialsCount = linkedCount
            });
        }

        _context.SoftDelete(category, GetCurrentUserId());
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Delete",
            "MaterialCategory",
            category.Id,
            $"Soft-deleted material category '{category.CategoryName}'.");

        TempData["Success"] = $"Category '{category.CategoryName}' removed.";
        return RedirectToAction(nameof(Index));
    }
}
