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
public class WorkerTypesController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IAuditService _auditService;

    public WorkerTypesController(SiteTrackDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    private int? GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.WorkerTypes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(wt =>
                wt.TypeName.ToLower().Contains(term) ||
                (wt.Description != null && wt.Description.ToLower().Contains(term)));
        }

        var workerTypes = await query
            .OrderBy(wt => wt.TypeName)
            .Select(wt => new
            {
                wt.Id,
                wt.TypeName,
                wt.DefaultDailyRate,
                wt.Description
            })
            .ToListAsync();

        var counts = await _context.SiteWorkers
            .AsNoTracking()
            .GroupBy(w => w.WorkerTypeId)
            .Select(g => new { WorkerTypeId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.WorkerTypeId, x => x.Count);

        return View(new WorkerTypesIndexViewModel
        {
            Search = search,
            WorkerTypes = workerTypes.Select(wt => new WorkerTypeListItemViewModel
            {
                Id = wt.Id,
                TypeName = wt.TypeName,
                DefaultDailyRate = wt.DefaultDailyRate,
                Description = wt.Description,
                WorkersCount = counts.GetValueOrDefault(wt.Id)
            }).ToList()
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new WorkerTypeFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WorkerTypeFormViewModel model)
    {
        var cleanedName = model.TypeName.Trim();
        var duplicate = await _context.WorkerTypes
            .AnyAsync(wt => wt.TypeName.ToLower() == cleanedName.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.TypeName), "A worker type with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var wt = new WorkerType
        {
            TypeName = cleanedName,
            DefaultDailyRate = model.DefaultDailyRate,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim()
        };

        _context.WorkerTypes.Add(wt);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Create",
            "WorkerType",
            wt.Id,
            $"Created worker type '{wt.TypeName}' (Default Rate: {wt.DefaultDailyRate:N0} RWF).");

        TempData["Success"] = $"Worker type '{wt.TypeName}' created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var wt = await _context.WorkerTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == id);
        if (wt == null)
        {
            return NotFound();
        }

        return View(new WorkerTypeFormViewModel
        {
            Id = wt.Id,
            TypeName = wt.TypeName,
            DefaultDailyRate = wt.DefaultDailyRate,
            Description = wt.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, WorkerTypeFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var wt = await _context.WorkerTypes.FirstOrDefaultAsync(w => w.Id == id);
        if (wt == null)
        {
            return NotFound();
        }

        var cleanedName = model.TypeName.Trim();
        var duplicate = await _context.WorkerTypes
            .AnyAsync(w => w.Id != id && w.TypeName.ToLower() == cleanedName.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.TypeName), "Another worker type already uses this name.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        wt.TypeName = cleanedName;
        wt.DefaultDailyRate = model.DefaultDailyRate;
        wt.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Update",
            "WorkerType",
            wt.Id,
            $"Updated worker type '{wt.TypeName}' (Default Rate: {wt.DefaultDailyRate:N0} RWF).");

        TempData["Success"] = $"Worker type '{wt.TypeName}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var wt = await _context.WorkerTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == id);
        if (wt == null)
        {
            return NotFound();
        }

        var linkedCount = await _context.SiteWorkers.CountAsync(w => w.WorkerTypeId == id);
        return View(new WorkerTypeDeleteViewModel
        {
            WorkerType = wt,
            LinkedWorkersCount = linkedCount
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var wt = await _context.WorkerTypes.FirstOrDefaultAsync(w => w.Id == id);
        if (wt == null)
        {
            return NotFound();
        }

        var linkedCount = await _context.SiteWorkers.CountAsync(w => w.WorkerTypeId == id);
        if (linkedCount > 0)
        {
            var error = $"Cannot delete worker type '{wt.TypeName}' because {linkedCount} active worker(s) are assigned to it.";
            ModelState.AddModelError(string.Empty, error);
            TempData["Error"] = error;
            return View("Delete", new WorkerTypeDeleteViewModel
            {
                WorkerType = wt,
                LinkedWorkersCount = linkedCount
            });
        }

        _context.SoftDelete(wt, GetCurrentUserId());
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Delete",
            "WorkerType",
            wt.Id,
            $"Soft-deleted worker type '{wt.TypeName}'.");

        TempData["Success"] = $"Worker type '{wt.TypeName}' removed.";
        return RedirectToAction(nameof(Index));
    }
}
