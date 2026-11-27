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
[RequirePermission(PermissionCatalog.CanManageSuppliers)]
public class SuppliersController : Controller
{
    private static readonly string[] AllowedStatuses = ["Active", "Inactive"];

    private readonly SiteTrackDbContext _context;
    private readonly IAuditService _auditService;

    public SuppliersController(SiteTrackDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    private int? GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? status)
    {
        var query = _context.Suppliers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(s =>
                s.SupplierName.ToLower().Contains(term) ||
                (s.ContactPerson != null && s.ContactPerson.ToLower().Contains(term)) ||
                (s.Location != null && s.Location.ToLower().Contains(term)) ||
                (s.MaterialsSupplied != null && s.MaterialsSupplied.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status) && AllowedStatuses.Contains(status))
        {
            query = query.Where(s => s.Status == status);
        }

        var suppliers = await query
            .OrderBy(s => s.SupplierName)
            .Select(s => new
            {
                s.Id,
                s.SupplierName,
                s.ContactPerson,
                s.Phone,
                s.Email,
                s.Location,
                s.MaterialsSupplied,
                s.Status
            })
            .ToListAsync();

        var supplierIds = suppliers.Select(s => s.Id).ToList();

        var purchaseStats = await _context.MaterialPurchases
            .AsNoTracking()
            .Where(mp => mp.SupplierId != null && supplierIds.Contains(mp.SupplierId.Value))
            .GroupBy(mp => mp.SupplierId!.Value)
            .Select(g => new
            {
                SupplierId = g.Key,
                Count = g.Count(),
                Total = g.Sum(x => x.TotalPrice)
            })
            .ToDictionaryAsync(x => x.SupplierId, x => (x.Count, x.Total));

        return View(new SuppliersIndexViewModel
        {
            Search = search,
            Status = status,
            Suppliers = suppliers.Select(s =>
            {
                var stat = purchaseStats.GetValueOrDefault(s.Id);
                return new SupplierListItemViewModel
                {
                    Id = s.Id,
                    SupplierName = s.SupplierName,
                    ContactPerson = s.ContactPerson,
                    Phone = s.Phone,
                    Email = s.Email,
                    Location = s.Location,
                    MaterialsSupplied = s.MaterialsSupplied,
                    Status = s.Status,
                    PurchaseCount = stat.Count,
                    TotalPurchasedValue = stat.Total
                };
            }).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var supplier = await _context.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);
        if (supplier == null)
        {
            return NotFound();
        }

        var history = await _context.MaterialPurchases
            .AsNoTracking()
            .Where(mp => mp.SupplierId == id)
            .OrderByDescending(mp => mp.PurchaseDate)
            .ThenByDescending(mp => mp.Id)
            .Select(mp => new SupplierPurchaseHistoryItemViewModel
            {
                PurchaseId = mp.Id,
                ProjectName = mp.Project != null ? mp.Project.ProjectName : $"Project #{mp.ProjectId}",
                MaterialName = mp.Material != null ? mp.Material.MaterialName : $"Material #{mp.MaterialId}",
                Unit = mp.Material != null ? mp.Material.Unit : string.Empty,
                Quantity = mp.Quantity,
                UnitPrice = mp.UnitPrice,
                TotalPrice = mp.TotalPrice,
                PurchaseDate = mp.PurchaseDate
            })
            .ToListAsync();

        return View(new SupplierDetailsViewModel
        {
            Supplier = supplier,
            PurchaseCount = history.Count,
            TotalPurchasedValue = history.Sum(h => h.TotalPrice),
            LastPurchaseDate = history.Count > 0 ? history.Max(h => h.PurchaseDate) : null,
            PurchaseHistory = history
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new SupplierFormViewModel { Status = "Active" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SupplierFormViewModel model)
    {
        var cleanedName = model.SupplierName.Trim();
        var duplicate = await _context.Suppliers
            .AnyAsync(s => s.SupplierName.ToLower() == cleanedName.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.SupplierName), "A supplier with this name already exists.");
        }

        if (!AllowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Select a valid supplier status.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var supplier = new Supplier
        {
            SupplierName = cleanedName,
            ContactPerson = string.IsNullOrWhiteSpace(model.ContactPerson) ? null : model.ContactPerson.Trim(),
            Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
            Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
            Location = string.IsNullOrWhiteSpace(model.Location) ? null : model.Location.Trim(),
            MaterialsSupplied = string.IsNullOrWhiteSpace(model.MaterialsSupplied) ? null : model.MaterialsSupplied.Trim(),
            Status = model.Status
        };

        _context.Suppliers.Add(supplier);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Create",
            "Supplier",
            supplier.Id,
            $"Created supplier '{supplier.SupplierName}' ({supplier.Location ?? "No location"}).");

        TempData["Success"] = $"Supplier '{supplier.SupplierName}' created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var supplier = await _context.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);
        if (supplier == null)
        {
            return NotFound();
        }

        return View(new SupplierFormViewModel
        {
            Id = supplier.Id,
            SupplierName = supplier.SupplierName,
            ContactPerson = supplier.ContactPerson,
            Phone = supplier.Phone,
            Email = supplier.Email,
            Location = supplier.Location,
            MaterialsSupplied = supplier.MaterialsSupplied,
            Status = supplier.Status
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SupplierFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.Id == id);
        if (supplier == null)
        {
            return NotFound();
        }

        var cleanedName = model.SupplierName.Trim();
        var duplicate = await _context.Suppliers
            .AnyAsync(s => s.Id != id && s.SupplierName.ToLower() == cleanedName.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.SupplierName), "Another supplier already uses this name.");
        }

        if (!AllowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Select a valid supplier status.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        supplier.SupplierName = cleanedName;
        supplier.ContactPerson = string.IsNullOrWhiteSpace(model.ContactPerson) ? null : model.ContactPerson.Trim();
        supplier.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        supplier.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
        supplier.Location = string.IsNullOrWhiteSpace(model.Location) ? null : model.Location.Trim();
        supplier.MaterialsSupplied = string.IsNullOrWhiteSpace(model.MaterialsSupplied) ? null : model.MaterialsSupplied.Trim();
        supplier.Status = model.Status;

        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Update",
            "Supplier",
            supplier.Id,
            $"Updated supplier '{supplier.SupplierName}' ({supplier.Status}).");

        TempData["Success"] = $"Supplier '{supplier.SupplierName}' updated.";
        return RedirectToAction(nameof(Details), new { id = supplier.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.Id == id);
        if (supplier == null)
        {
            return NotFound();
        }

        supplier.Status = supplier.Status == "Active" ? "Inactive" : "Active";
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "ToggleStatus",
            "Supplier",
            supplier.Id,
            $"Changed supplier '{supplier.SupplierName}' status to '{supplier.Status}'.");

        TempData["Success"] = $"Supplier '{supplier.SupplierName}' is now {supplier.Status}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var supplier = await _context.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);
        if (supplier == null)
        {
            return NotFound();
        }

        ViewBag.LinkedPurchasesCount = await _context.MaterialPurchases.CountAsync(mp => mp.SupplierId == id);
        return View(supplier);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.Id == id);
        if (supplier == null)
        {
            return NotFound();
        }

        _context.SoftDelete(supplier, GetCurrentUserId());
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Delete",
            "Supplier",
            supplier.Id,
            $"Soft-deleted supplier '{supplier.SupplierName}'.");

        TempData["Success"] = $"Supplier '{supplier.SupplierName}' removed.";
        return RedirectToAction(nameof(Index));
    }
}
