using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

[Authorize]
public class WorkerAttendanceController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;
    private readonly ILaborService _laborService;

    public WorkerAttendanceController(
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

    private async Task<List<SelectItemOption>> LoadAccessibleProjectsAsync(int userId, bool isAdmin, bool excludeCancelled = false)
    {
        var query = _projectScopeService.ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin);
        if (excludeCancelled)
        {
            query = query.Where(p => p.Status != "Cancelled");
        }

        return await query
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = p.ProjectName })
            .ToListAsync();
    }

    private async Task<List<SelectItemOption>> LoadActiveWorkersAsync()
    {
        return await _context.SiteWorkers
            .AsNoTracking()
            .Where(w => w.Status == "Active")
            .OrderBy(w => w.FullName)
            .Select(w => new SelectItemOption
            {
                Id = w.Id,
                Label = $"{w.FullName} ({w.WorkerType!.TypeName} - {w.DailyRate:N0} RWF)"
            })
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? projectId, int? workerId, DateTime? workDate, string? status)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var accessibleIds = await _projectScopeService.GetAccessibleProjectIdsAsync(userId, isAdmin);

        var query = _context.WorkerAttendances
            .AsNoTracking()
            .Where(a => accessibleIds.Contains(a.ProjectId));

        if (projectId.HasValue && projectId.Value > 0)
        {
            if (!accessibleIds.Contains(projectId.Value))
            {
                return Forbid();
            }

            query = query.Where(a => a.ProjectId == projectId.Value);
        }

        if (workerId.HasValue && workerId.Value > 0)
        {
            query = query.Where(a => a.WorkerId == workerId.Value);
        }

        if (workDate.HasValue)
        {
            var d = workDate.Value.Date;
            query = query.Where(a => a.WorkDate == d);
        }

        if (!string.IsNullOrWhiteSpace(status) && LaborService.AllowedAttendanceStatuses.Contains(status))
        {
            query = query.Where(a => a.AttendanceStatus == status);
        }

        var records = await query
            .OrderByDescending(a => a.WorkDate)
            .ThenBy(a => a.Worker!.FullName)
            .Select(a => new
            {
                a.Id,
                a.ProjectId,
                ProjectName = a.Project != null ? a.Project.ProjectName : $"Project #{a.ProjectId}",
                a.WorkerId,
                WorkerName = a.Worker != null ? a.Worker.FullName : $"Worker #{a.WorkerId}",
                WorkerTypeName = a.Worker != null && a.Worker.WorkerType != null ? a.Worker.WorkerType.TypeName : "General",
                a.WorkDate,
                a.AttendanceStatus,
                a.WorkDescription
            })
            .ToListAsync();

        var attendanceIds = records.Select(r => r.Id).ToList();
        var paidAttendanceIds = (await _context.WorkerPayments
                .AsNoTracking()
                .Where(p => attendanceIds.Contains(p.AttendanceId))
                .Select(p => p.AttendanceId)
                .ToListAsync())
            .ToHashSet();

        var workersFilterList = await _context.SiteWorkers
            .AsNoTracking()
            .OrderBy(w => w.FullName)
            .Select(w => new SelectItemOption { Id = w.Id, Label = w.FullName })
            .ToListAsync();

        return View(new WorkerAttendanceIndexViewModel
        {
            ProjectId = projectId,
            WorkerId = workerId,
            WorkDate = workDate,
            StatusFilter = status,
            PresentCount = records.Count(r => r.AttendanceStatus == "Present"),
            HalfDayCount = records.Count(r => r.AttendanceStatus == "Half-Day"),
            AbsentCount = records.Count(r => r.AttendanceStatus == "Absent"),
            Projects = await LoadAccessibleProjectsAsync(userId, isAdmin),
            Workers = workersFilterList,
            Attendances = records.Select(r => new WorkerAttendanceListItemViewModel
            {
                Id = r.Id,
                ProjectId = r.ProjectId,
                ProjectName = r.ProjectName,
                WorkerId = r.WorkerId,
                WorkerName = r.WorkerName,
                WorkerTypeName = r.WorkerTypeName,
                WorkDate = r.WorkDate,
                AttendanceStatus = r.AttendanceStatus,
                WorkDescription = r.WorkDescription,
                HasPayment = paidAttendanceIds.Contains(r.Id)
            }).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? projectId)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        return View(new WorkerAttendanceFormViewModel
        {
            ProjectId = projectId ?? 0,
            WorkDate = DateTime.UtcNow.Date,
            AttendanceStatus = "Present",
            Projects = await LoadAccessibleProjectsAsync(userId, isAdmin, excludeCancelled: true),
            ActiveWorkers = await LoadActiveWorkersAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WorkerAttendanceFormViewModel model)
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
            model.Projects = await LoadAccessibleProjectsAsync(userId, isAdmin, excludeCancelled: true);
            model.ActiveWorkers = await LoadActiveWorkersAsync();
            return View(model);
        }

        var result = await _laborService.RecordAttendanceAsync(
            new AttendanceInput(model.ProjectId, model.WorkerId, model.WorkDate, model.AttendanceStatus, model.WorkDescription),
            userId);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not record attendance.");
            model.Projects = await LoadAccessibleProjectsAsync(userId, isAdmin, excludeCancelled: true);
            model.ActiveWorkers = await LoadActiveWorkersAsync();
            return View(model);
        }

        TempData["Success"] = "Worker attendance recorded.";
        return RedirectToAction(nameof(Index), new { projectId = model.ProjectId, workDate = model.WorkDate.ToString("yyyy-MM-dd") });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var existing = await _context.WorkerAttendances
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);
        if (existing == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, existing.ProjectId))
        {
            return Forbid();
        }

        return View(new WorkerAttendanceFormViewModel
        {
            Id = existing.Id,
            ProjectId = existing.ProjectId,
            WorkerId = existing.WorkerId,
            WorkDate = existing.WorkDate,
            AttendanceStatus = existing.AttendanceStatus,
            WorkDescription = existing.WorkDescription,
            Projects = await LoadAccessibleProjectsAsync(userId, isAdmin, excludeCancelled: true),
            ActiveWorkers = await LoadActiveWorkersAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, WorkerAttendanceFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existing = await _context.WorkerAttendances
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);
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
            model.Projects = await LoadAccessibleProjectsAsync(userId, isAdmin, excludeCancelled: true);
            model.ActiveWorkers = await LoadActiveWorkersAsync();
            return View(model);
        }

        var result = await _laborService.UpdateAttendanceAsync(
            id,
            new AttendanceInput(model.ProjectId, model.WorkerId, model.WorkDate, model.AttendanceStatus, model.WorkDescription),
            userId);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not update attendance.");
            model.Projects = await LoadAccessibleProjectsAsync(userId, isAdmin, excludeCancelled: true);
            model.ActiveWorkers = await LoadActiveWorkersAsync();
            return View(model);
        }

        TempData["Success"] = "Attendance record updated.";
        return RedirectToAction(nameof(Index), new { projectId = model.ProjectId, workDate = model.WorkDate.ToString("yyyy-MM-dd") });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await _context.WorkerAttendances
            .AsNoTracking()
            .Include(a => a.Project)
            .Include(a => a.Worker)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (existing == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), existing.ProjectId))
        {
            return Forbid();
        }

        return View(new WorkerAttendanceDeleteViewModel
        {
            Attendance = existing,
            ProjectName = existing.Project?.ProjectName ?? $"Project #{existing.ProjectId}",
            WorkerName = existing.Worker?.FullName ?? $"Worker #{existing.WorkerId}",
            HasLinkedPayment = await _context.WorkerPayments.AnyAsync(p => p.AttendanceId == id)
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var existing = await _context.WorkerAttendances
            .AsNoTracking()
            .Include(a => a.Project)
            .Include(a => a.Worker)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (existing == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), existing.ProjectId))
        {
            return Forbid();
        }

        var result = await _laborService.DeleteAttendanceAsync(id, userId);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Cannot delete attendance.");
            return View("Delete", new WorkerAttendanceDeleteViewModel
            {
                Attendance = existing,
                ProjectName = existing.Project?.ProjectName ?? $"Project #{existing.ProjectId}",
                WorkerName = existing.Worker?.FullName ?? $"Worker #{existing.WorkerId}",
                HasLinkedPayment = true
            });
        }

        TempData["Success"] = "Attendance record removed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> BulkMark(int? projectId, DateTime? workDate)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var projects = await LoadAccessibleProjectsAsync(userId, isAdmin, excludeCancelled: true);

        var selectedProjectId = projectId ?? projects.FirstOrDefault()?.Id ?? 0;
        if (selectedProjectId > 0 && !await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, selectedProjectId))
        {
            return Forbid();
        }

        var targetDate = (workDate ?? DateTime.UtcNow.Date).Date;
        return View(await BuildBulkSheetAsync(selectedProjectId, targetDate, projects));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkMark(BulkAttendanceSheetViewModel model)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var projects = await LoadAccessibleProjectsAsync(userId, isAdmin, excludeCancelled: true);

        if (model.ProjectId <= 0 || !await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, model.ProjectId))
        {
            if (model.ProjectId > 0 && !isAdmin)
            {
                return Forbid();
            }

            ModelState.AddModelError(nameof(model.ProjectId), "Select an accessible project.");
        }

        var selectedEntries = model.Rows
            .Where(r => r.Selected)
            .Select(r => new BulkAttendanceEntryInput(r.WorkerId, r.AttendanceStatus, r.WorkDescription))
            .ToList();

        if (!ModelState.IsValid)
        {
            var rebuilt = await BuildBulkSheetAsync(model.ProjectId, model.WorkDate.Date, projects);
            return View(rebuilt);
        }

        var result = await _laborService.BulkMarkAttendanceAsync(
            new BulkAttendanceInput(model.ProjectId, model.WorkDate.Date, selectedEntries),
            userId);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not save bulk attendance.");
            var rebuilt = await BuildBulkSheetAsync(model.ProjectId, model.WorkDate.Date, projects);
            return View(rebuilt);
        }

        TempData["Success"] = $"Saved attendance for {result.AffectedCount} worker(s) on {model.WorkDate:yyyy-MM-dd}.";
        return RedirectToAction(nameof(Index), new { projectId = model.ProjectId, workDate = model.WorkDate.ToString("yyyy-MM-dd") });
    }

    private async Task<BulkAttendanceSheetViewModel> BuildBulkSheetAsync(
        int projectId,
        DateTime targetDate,
        List<SelectItemOption> projects)
    {
        var existingByWorker = projectId > 0
            ? await _context.WorkerAttendances
                .AsNoTracking()
                .Where(a => a.ProjectId == projectId && a.WorkDate == targetDate)
                .ToDictionaryAsync(a => a.WorkerId, a => a.AttendanceStatus)
            : new Dictionary<int, string>();

        var activeWorkers = await _context.SiteWorkers
            .AsNoTracking()
            .Where(w => w.Status == "Active")
            .OrderBy(w => w.FullName)
            .Select(w => new
            {
                w.Id,
                w.FullName,
                WorkerTypeName = w.WorkerType != null ? w.WorkerType.TypeName : "General",
                w.DailyRate
            })
            .ToListAsync();

        return new BulkAttendanceSheetViewModel
        {
            ProjectId = projectId,
            WorkDate = targetDate,
            Projects = projects,
            Rows = activeWorkers.Select(w =>
            {
                var alreadyMarked = existingByWorker.TryGetValue(w.Id, out var existingStatus);
                return new BulkAttendanceRowViewModel
                {
                    WorkerId = w.Id,
                    FullName = w.FullName,
                    WorkerTypeName = w.WorkerTypeName,
                    DailyRate = w.DailyRate,
                    AlreadyMarked = alreadyMarked,
                    ExistingStatus = existingStatus,
                    Selected = !alreadyMarked,
                    AttendanceStatus = existingStatus ?? "Present"
                };
            }).ToList()
        };
    }
}
