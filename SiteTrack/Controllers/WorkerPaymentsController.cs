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
[RequirePermission(PermissionCatalog.CanApprovePayments)]
public class WorkerPaymentsController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;
    private readonly ILaborService _laborService;

    public WorkerPaymentsController(
        SiteTrackDbContext context,
        IProjectScopeService projectScopeService,
        ILaborService laborService)
    {
        _context = context;
        _projectScopeService = projectScopeService;
        _laborService = laborService;
    }

    private int GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private async Task<List<EligibleAttendanceOptionViewModel>> LoadEligibleAttendancesAsync(int userId, bool isAdmin)
    {
        var accessibleIds = await _projectScopeService.GetAccessibleProjectIdsAsync(userId, isAdmin);
        var paidAttendanceIds = await _context.WorkerPayments
            .AsNoTracking()
            .Select(p => p.AttendanceId)
            .ToListAsync();

        return await _context.WorkerAttendances
            .AsNoTracking()
            .Where(a =>
                accessibleIds.Contains(a.ProjectId) &&
                a.AttendanceStatus == "Present" &&
                !paidAttendanceIds.Contains(a.Id))
            .OrderByDescending(a => a.WorkDate)
            .ThenBy(a => a.Worker!.FullName)
            .Select(a => new EligibleAttendanceOptionViewModel
            {
                AttendanceId = a.Id,
                ProjectId = a.ProjectId,
                ProjectName = a.Project != null ? a.Project.ProjectName : $"Project #{a.ProjectId}",
                WorkerId = a.WorkerId,
                WorkerName = a.Worker != null ? a.Worker.FullName : $"Worker #{a.WorkerId}",
                WorkDate = a.WorkDate,
                DailyRate = a.Worker != null ? a.Worker.DailyRate : 0m
            })
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        int? projectId,
        int? workerId,
        string? paymentStatus,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var accessibleIds = await _projectScopeService.GetAccessibleProjectIdsAsync(userId, isAdmin);

        var query = _context.WorkerPayments
            .AsNoTracking()
            .Where(p => accessibleIds.Contains(p.ProjectId));

        if (projectId.HasValue && projectId.Value > 0)
        {
            if (!accessibleIds.Contains(projectId.Value))
            {
                return Forbid();
            }

            query = query.Where(p => p.ProjectId == projectId.Value);
        }

        if (workerId.HasValue && workerId.Value > 0)
        {
            query = query.Where(p => p.WorkerId == workerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(paymentStatus) && LaborService.AllowedPaymentStatuses.Contains(paymentStatus))
        {
            query = query.Where(p => p.PaymentStatus == paymentStatus);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(p => p.WorkDate >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date;
            query = query.Where(p => p.WorkDate <= end);
        }

        var payments = await query
            .OrderByDescending(p => p.WorkDate)
            .ThenByDescending(p => p.Id)
            .Select(p => new WorkerPaymentListItemViewModel
            {
                Id = p.Id,
                ProjectId = p.ProjectId,
                ProjectName = p.Project != null ? p.Project.ProjectName : $"Project #{p.ProjectId}",
                WorkerId = p.WorkerId,
                WorkerName = p.Worker != null ? p.Worker.FullName : $"Worker #{p.WorkerId}",
                AttendanceId = p.AttendanceId,
                WorkDate = p.WorkDate,
                DailyRate = p.DailyRate,
                AmountOwed = p.AmountOwed,
                AmountPaid = p.AmountPaid,
                PaymentStatus = p.PaymentStatus,
                PaidByName = p.PaidBy != null ? p.PaidBy.FullName : null
            })
            .ToListAsync();

        var projects = await _projectScopeService
            .ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin)
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = p.ProjectName })
            .ToListAsync();

        var workers = await _context.SiteWorkers
            .AsNoTracking()
            .OrderBy(w => w.FullName)
            .Select(w => new SelectItemOption { Id = w.Id, Label = w.FullName })
            .ToListAsync();

        return View(new WorkerPaymentsIndexViewModel
        {
            ProjectId = projectId,
            WorkerId = workerId,
            PaymentStatus = paymentStatus,
            FromDate = fromDate,
            ToDate = toDate,
            TotalOwed = payments.Sum(p => p.AmountOwed),
            TotalPaid = payments.Where(p => p.PaymentStatus == "Paid").Sum(p => p.AmountPaid),
            TotalPending = payments.Where(p => p.PaymentStatus == "Pending").Sum(p => p.AmountOwed - p.AmountPaid),
            Projects = projects,
            Workers = workers,
            Payments = payments
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var payment = await _context.WorkerPayments
            .AsNoTracking()
            .Include(p => p.Project)
            .Include(p => p.Worker)
                .ThenInclude(w => w!.WorkerType)
            .Include(p => p.Attendance)
            .Include(p => p.PaidBy)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (payment == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), payment.ProjectId))
        {
            return Forbid();
        }

        return View(new WorkerPaymentDetailsViewModel
        {
            Payment = payment,
            ProjectName = payment.Project?.ProjectName ?? $"Project #{payment.ProjectId}",
            WorkerName = payment.Worker?.FullName ?? $"Worker #{payment.WorkerId}",
            WorkerTypeName = payment.Worker?.WorkerType?.TypeName ?? "General",
            AttendanceStatus = payment.Attendance?.AttendanceStatus ?? "Present",
            PaidByName = payment.PaidBy?.FullName
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? attendanceId)
    {
        var options = await LoadEligibleAttendancesAsync(GetCurrentUserId(), User.IsInRole("Admin"));
        var selected = attendanceId.HasValue
            ? options.FirstOrDefault(o => o.AttendanceId == attendanceId.Value)
            : options.FirstOrDefault();

        return View(new WorkerPaymentCreateViewModel
        {
            AttendanceId = selected?.AttendanceId ?? 0,
            DailyRate = selected?.DailyRate ?? 0m,
            AmountOwed = selected?.DailyRate ?? 0m,
            AmountPaid = selected?.DailyRate ?? 0m,
            PaymentStatus = "Paid",
            EligibleAttendances = options
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WorkerPaymentCreateViewModel model)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var attendance = await _context.WorkerAttendances
            .AsNoTracking()
            .Include(a => a.Worker)
            .FirstOrDefaultAsync(a => a.Id == model.AttendanceId);

        if (attendance != null)
        {
            if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, attendance.ProjectId))
            {
                return Forbid();
            }

            model.DailyRate = attendance.Worker?.DailyRate ?? model.DailyRate;
            model.AmountOwed = model.DailyRate;
        }

        if (!ModelState.IsValid)
        {
            model.EligibleAttendances = await LoadEligibleAttendancesAsync(userId, isAdmin);
            return View(model);
        }

        var result = await _laborService.RecordPaymentAsync(
            new PaymentCreateInput(model.AttendanceId, model.AmountPaid, model.PaymentStatus, model.Notes),
            userId);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not record payment.");
            model.EligibleAttendances = await LoadEligibleAttendancesAsync(userId, isAdmin);
            return View(model);
        }

        TempData["Success"] = "Worker wage payment recorded cleanly.";
        return RedirectToAction(nameof(Details), new { id = result.EntityId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var payment = await _context.WorkerPayments
            .AsNoTracking()
            .Include(p => p.Project)
            .Include(p => p.Worker)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (payment == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), payment.ProjectId))
        {
            return Forbid();
        }

        return View(new WorkerPaymentEditViewModel
        {
            Id = payment.Id,
            AttendanceId = payment.AttendanceId,
            ProjectName = payment.Project?.ProjectName ?? $"Project #{payment.ProjectId}",
            WorkerName = payment.Worker?.FullName ?? $"Worker #{payment.WorkerId}",
            WorkDate = payment.WorkDate,
            DailyRate = payment.DailyRate,
            AmountOwed = payment.AmountOwed,
            AmountPaid = payment.AmountPaid,
            PaymentStatus = payment.PaymentStatus,
            Notes = payment.Notes
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, WorkerPaymentEditViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var payment = await _context.WorkerPayments
            .AsNoTracking()
            .Include(p => p.Project)
            .Include(p => p.Worker)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (payment == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), payment.ProjectId))
        {
            return Forbid();
        }

        model.ProjectName = payment.Project?.ProjectName ?? $"Project #{payment.ProjectId}";
        model.WorkerName = payment.Worker?.FullName ?? $"Worker #{payment.WorkerId}";
        model.WorkDate = payment.WorkDate;
        model.DailyRate = payment.DailyRate;
        model.AmountOwed = payment.AmountOwed;
        model.AttendanceId = payment.AttendanceId;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _laborService.UpdatePaymentAsync(
            id,
            new PaymentUpdateInput(model.AmountPaid, model.PaymentStatus, model.Notes),
            userId);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not update payment.");
            return View(model);
        }

        TempData["Success"] = "Worker payment updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkPaid(int id)
    {
        var payment = await _context.WorkerPayments
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
        if (payment == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), payment.ProjectId))
        {
            return Forbid();
        }

        var result = await _laborService.MarkPaymentPaidAsync(id, userId);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = $"Payment #{id} marked Paid.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BatchSettle(List<int>? selectedPaymentIds)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        IReadOnlyList<int>? scopedIds = isAdmin
            ? null
            : await _projectScopeService.GetAccessibleProjectIdsAsync(userId, false);

        var result = await _laborService.BatchSettlePaymentsAsync(selectedPaymentIds ?? [], userId, scopedIds);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage ?? "No payments settled.";
        }
        else
        {
            TempData["Success"] = $"Settled {result.AffectedCount} Pending wage payment(s) to Paid.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var payment = await _context.WorkerPayments
            .AsNoTracking()
            .Include(p => p.Project)
            .Include(p => p.Worker)
                .ThenInclude(w => w!.WorkerType)
            .Include(p => p.Attendance)
            .Include(p => p.PaidBy)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (payment == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), payment.ProjectId))
        {
            return Forbid();
        }

        return View(new WorkerPaymentDetailsViewModel
        {
            Payment = payment,
            ProjectName = payment.Project?.ProjectName ?? $"Project #{payment.ProjectId}",
            WorkerName = payment.Worker?.FullName ?? $"Worker #{payment.WorkerId}",
            WorkerTypeName = payment.Worker?.WorkerType?.TypeName ?? "General",
            AttendanceStatus = payment.Attendance?.AttendanceStatus ?? "Present",
            PaidByName = payment.PaidBy?.FullName
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var payment = await _context.WorkerPayments
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
        if (payment == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), payment.ProjectId))
        {
            return Forbid();
        }

        await _laborService.DeletePaymentAsync(id, userId);
        TempData["Success"] = "Worker payment soft-deleted cleanly.";
        return RedirectToAction(nameof(Index));
    }
}
