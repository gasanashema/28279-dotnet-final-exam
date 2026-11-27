using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

[Authorize]
public class SiteWorkersController : Controller
{
    private static readonly string[] AllowedStatuses = ["Active", "Inactive"];

    private readonly SiteTrackDbContext _context;
    private readonly IAuditService _auditService;

    public SiteWorkersController(SiteTrackDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    private int? GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private async Task<List<WorkerTypeOptionViewModel>> LoadWorkerTypesAsync()
    {
        return await _context.WorkerTypes
            .AsNoTracking()
            .OrderBy(wt => wt.TypeName)
            .Select(wt => new WorkerTypeOptionViewModel
            {
                Id = wt.Id,
                TypeName = wt.TypeName,
                DefaultDailyRate = wt.DefaultDailyRate
            })
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? workerTypeId, string? status, string? search)
    {
        var query = _context.SiteWorkers
            .AsNoTracking()
            .Include(w => w.WorkerType)
            .AsQueryable();

        if (workerTypeId.HasValue && workerTypeId.Value > 0)
        {
            query = query.Where(w => w.WorkerTypeId == workerTypeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && AllowedStatuses.Contains(status))
        {
            query = query.Where(w => w.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(w =>
                w.FullName.ToLower().Contains(term) ||
                (w.Phone != null && w.Phone.ToLower().Contains(term)));
        }

        var workers = await query
            .OrderBy(w => w.FullName)
            .Select(w => new
            {
                w.Id,
                w.WorkerTypeId,
                WorkerTypeName = w.WorkerType != null ? w.WorkerType.TypeName : "General",
                w.FullName,
                w.Phone,
                w.DailyRate,
                w.Status
            })
            .ToListAsync();

        var workerIds = workers.Select(w => w.Id).ToList();
        var attendanceCounts = await _context.WorkerAttendances
            .AsNoTracking()
            .Where(a => workerIds.Contains(a.WorkerId))
            .GroupBy(a => a.WorkerId)
            .Select(g => new { WorkerId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.WorkerId, x => x.Count);

        return View(new SiteWorkersIndexViewModel
        {
            WorkerTypeId = workerTypeId,
            Status = status,
            Search = search,
            WorkerTypes = await LoadWorkerTypesAsync(),
            Workers = workers.Select(w => new SiteWorkerListItemViewModel
            {
                Id = w.Id,
                WorkerTypeId = w.WorkerTypeId,
                WorkerTypeName = w.WorkerTypeName,
                FullName = w.FullName,
                Phone = w.Phone,
                DailyRate = w.DailyRate,
                Status = w.Status,
                AttendanceCount = attendanceCounts.GetValueOrDefault(w.Id)
            }).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var worker = await _context.SiteWorkers
            .AsNoTracking()
            .Include(w => w.WorkerType)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (worker == null)
        {
            return NotFound();
        }

        var attendances = await _context.WorkerAttendances
            .AsNoTracking()
            .Where(a => a.WorkerId == id)
            .Select(a => a.AttendanceStatus)
            .ToListAsync();

        var payments = await _context.WorkerPayments
            .AsNoTracking()
            .Where(p => p.WorkerId == id)
            .Select(p => new { p.PaymentStatus, p.AmountPaid, p.AmountOwed })
            .ToListAsync();

        return View(new SiteWorkerDetailsViewModel
        {
            Worker = worker,
            WorkerTypeName = worker.WorkerType?.TypeName ?? "General",
            TypeDefaultRate = worker.WorkerType?.DefaultDailyRate ?? worker.DailyRate,
            TotalAttendances = attendances.Count,
            PresentDays = attendances.Count(s => s == "Present"),
            TotalPaid = payments.Where(p => p.PaymentStatus == "Paid").Sum(p => p.AmountPaid),
            TotalPending = payments.Where(p => p.PaymentStatus == "Pending").Sum(p => p.AmountOwed)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var types = await LoadWorkerTypesAsync();
        return View(new SiteWorkerFormViewModel
        {
            Status = "Active",
            WorkerTypeId = types.FirstOrDefault()?.Id ?? 0,
            DailyRate = types.FirstOrDefault()?.DefaultDailyRate,
            WorkerTypes = types
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SiteWorkerFormViewModel model)
    {
        var workerType = await _context.WorkerTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(wt => wt.Id == model.WorkerTypeId);
        if (workerType == null)
        {
            ModelState.AddModelError(nameof(model.WorkerTypeId), "Select a valid worker type.");
        }
        else if (!model.DailyRate.HasValue)
        {
            // Server fallback pre-filling DailyRate from selected WorkerType.DefaultDailyRate when omitted.
            model.DailyRate = workerType.DefaultDailyRate;
        }

        if (!AllowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Select a valid status.");
        }

        if (!ModelState.IsValid)
        {
            model.WorkerTypes = await LoadWorkerTypesAsync();
            return View(model);
        }

        var worker = new SiteWorker
        {
            WorkerTypeId = model.WorkerTypeId,
            FullName = model.FullName.Trim(),
            Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
            DailyRate = model.DailyRate!.Value,
            Status = model.Status
        };

        _context.SiteWorkers.Add(worker);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Create",
            "SiteWorker",
            worker.Id,
            $"Registered site worker '{worker.FullName}' ({workerType!.TypeName}, Rate: {worker.DailyRate:N0} RWF).");

        TempData["Success"] = $"Worker '{worker.FullName}' registered.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var worker = await _context.SiteWorkers
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == id);
        if (worker == null)
        {
            return NotFound();
        }

        return View(new SiteWorkerFormViewModel
        {
            Id = worker.Id,
            WorkerTypeId = worker.WorkerTypeId,
            FullName = worker.FullName,
            Phone = worker.Phone,
            DailyRate = worker.DailyRate,
            Status = worker.Status,
            WorkerTypes = await LoadWorkerTypesAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SiteWorkerFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var worker = await _context.SiteWorkers.FirstOrDefaultAsync(w => w.Id == id);
        if (worker == null)
        {
            return NotFound();
        }

        var workerType = await _context.WorkerTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(wt => wt.Id == model.WorkerTypeId);
        if (workerType == null)
        {
            ModelState.AddModelError(nameof(model.WorkerTypeId), "Select a valid worker type.");
        }
        else if (!model.DailyRate.HasValue)
        {
            model.DailyRate = workerType.DefaultDailyRate;
        }

        if (!AllowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Select a valid status.");
        }

        if (!ModelState.IsValid)
        {
            model.WorkerTypes = await LoadWorkerTypesAsync();
            return View(model);
        }

        worker.WorkerTypeId = model.WorkerTypeId;
        worker.FullName = model.FullName.Trim();
        worker.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        worker.DailyRate = model.DailyRate!.Value;
        worker.Status = model.Status;

        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Update",
            "SiteWorker",
            worker.Id,
            $"Updated site worker '{worker.FullName}' (Rate: {worker.DailyRate:N0} RWF, {worker.Status}).");

        TempData["Success"] = $"Worker '{worker.FullName}' updated.";
        return RedirectToAction(nameof(Details), new { id = worker.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var worker = await _context.SiteWorkers.FirstOrDefaultAsync(w => w.Id == id);
        if (worker == null)
        {
            return NotFound();
        }

        worker.Status = worker.Status == "Active" ? "Inactive" : "Active";
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "ToggleStatus",
            "SiteWorker",
            worker.Id,
            $"Changed worker '{worker.FullName}' status to '{worker.Status}'.");

        TempData["Success"] = $"Worker '{worker.FullName}' is now {worker.Status}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var worker = await _context.SiteWorkers
            .AsNoTracking()
            .Include(w => w.WorkerType)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (worker == null)
        {
            return NotFound();
        }

        return View(worker);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var worker = await _context.SiteWorkers.FirstOrDefaultAsync(w => w.Id == id);
        if (worker == null)
        {
            return NotFound();
        }

        _context.SoftDelete(worker, GetCurrentUserId());
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Delete",
            "SiteWorker",
            worker.Id,
            $"Soft-deleted worker '{worker.FullName}'.");

        TempData["Success"] = $"Worker '{worker.FullName}' removed.";
        return RedirectToAction(nameof(Index));
    }
}
