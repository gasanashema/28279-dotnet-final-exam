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
public class DailySiteReportsController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;
    private readonly IFileUploadService _fileUploadService;
    private readonly IAuditService _auditService;

    public DailySiteReportsController(
        SiteTrackDbContext context,
        IProjectScopeService projectScopeService,
        IFileUploadService fileUploadService,
        IAuditService auditService)
    {
        _context = context;
        _projectScopeService = projectScopeService;
        _fileUploadService = fileUploadService;
        _auditService = auditService;
    }

    private int GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private async Task<List<SelectItemOption>> LoadProjectsAsync(int userId, bool isAdmin, bool excludeCancelled = false)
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

    [HttpGet]
    public async Task<IActionResult> Index(int? projectId, DateTime? fromDate, DateTime? toDate, string? search)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var accessibleIds = await _projectScopeService.GetAccessibleProjectIdsAsync(userId, isAdmin);

        var query = _context.DailySiteReports
            .AsNoTracking()
            .Where(r => accessibleIds.Contains(r.ProjectId));

        if (projectId.HasValue && projectId.Value > 0)
        {
            if (!accessibleIds.Contains(projectId.Value))
            {
                return Forbid();
            }

            query = query.Where(r => r.ProjectId == projectId.Value);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(r => r.ReportDate >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date;
            query = query.Where(r => r.ReportDate <= end);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(r =>
                r.WorkCompleted.ToLower().Contains(term) ||
                (r.ChallengesEncountered != null && r.ChallengesEncountered.ToLower().Contains(term)) ||
                (r.MaterialsConsumedSummary != null && r.MaterialsConsumedSummary.ToLower().Contains(term)));
        }

        var reports = await query
            .OrderByDescending(r => r.ReportDate)
            .ThenByDescending(r => r.Id)
            .Select(r => new DailySiteReportListItemViewModel
            {
                Id = r.Id,
                ProjectId = r.ProjectId,
                ProjectName = r.Project != null ? r.Project.ProjectName : $"Project #{r.ProjectId}",
                ReportDate = r.ReportDate,
                WorkCompleted = r.WorkCompleted,
                WorkersPresentCount = r.WorkersPresentCount,
                PhotosCount = r.Photos.Count(p => !p.IsDeleted),
                RecordedByName = r.RecordedBy != null ? r.RecordedBy.FullName : "System"
            })
            .ToListAsync();

        return View(new DailySiteReportsIndexViewModel
        {
            ProjectId = projectId,
            FromDate = fromDate,
            ToDate = toDate,
            Search = search,
            Projects = await LoadProjectsAsync(userId, isAdmin),
            Reports = reports
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var report = await _context.DailySiteReports
            .AsNoTracking()
            .Include(r => r.Project)
            .Include(r => r.RecordedBy)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (report == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), report.ProjectId))
        {
            return Forbid();
        }

        var photos = await _context.DailySiteReportPhotos
            .AsNoTracking()
            .Where(p => p.DailySiteReportId == id)
            .OrderBy(p => p.Id)
            .Select(p => new DailySiteReportPhotoItemViewModel
            {
                Id = p.Id,
                FilePath = p.FilePath,
                Caption = p.Caption
            })
            .ToListAsync();

        return View(new DailySiteReportDetailsViewModel
        {
            Report = report,
            ProjectName = report.Project?.ProjectName ?? $"Project #{report.ProjectId}",
            RecordedByName = report.RecordedBy?.FullName ?? "System",
            Photos = photos
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? projectId)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        return View(new DailySiteReportFormViewModel
        {
            ProjectId = projectId ?? 0,
            ReportDate = DateTime.UtcNow.Date,
            Projects = await LoadProjectsAsync(userId, isAdmin, excludeCancelled: true)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DailySiteReportFormViewModel model)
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

        var uploadedPaths = new List<string>();
        if (ModelState.IsValid && model.Photos != null)
        {
            foreach (var file in model.Photos.Where(f => f != null && f.Length > 0))
            {
                var upload = await _fileUploadService.SaveEvidenceFileAsync(file, "reports", allowPdf: false);
                if (!upload.Success)
                {
                    ModelState.AddModelError(nameof(model.Photos), upload.ErrorMessage ?? "Invalid photo upload.");
                    break;
                }

                if (!string.IsNullOrWhiteSpace(upload.RelativePath))
                {
                    uploadedPaths.Add(upload.RelativePath);
                }
            }
        }

        if (!ModelState.IsValid)
        {
            model.Projects = await LoadProjectsAsync(userId, isAdmin, excludeCancelled: true);
            return View(model);
        }

        var report = new DailySiteReport
        {
            ProjectId = model.ProjectId,
            ReportDate = model.ReportDate.Date,
            WorkCompleted = model.WorkCompleted.Trim(),
            WorkersPresentCount = model.WorkersPresentCount,
            MaterialsConsumedSummary = string.IsNullOrWhiteSpace(model.MaterialsConsumedSummary) ? null : model.MaterialsConsumedSummary.Trim(),
            ChallengesEncountered = string.IsNullOrWhiteSpace(model.ChallengesEncountered) ? null : model.ChallengesEncountered.Trim(),
            PlannedNextDayWork = string.IsNullOrWhiteSpace(model.PlannedNextDayWork) ? null : model.PlannedNextDayWork.Trim(),
            RecordedById = userId
        };

        var caption = string.IsNullOrWhiteSpace(model.PhotoCaption) ? null : model.PhotoCaption.Trim();
        foreach (var path in uploadedPaths)
        {
            report.Photos.Add(new DailySiteReportPhoto
            {
                FilePath = path,
                Caption = caption
            });
        }

        _context.DailySiteReports.Add(report);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            userId,
            "Create",
            "DailySiteReport",
            report.Id,
            $"Submitted daily site report #{report.Id} for project #{report.ProjectId} ({report.ReportDate:yyyy-MM-dd}, {uploadedPaths.Count} photo(s)).");

        TempData["Success"] = $"Daily Site Report recorded with {uploadedPaths.Count} photo(s).";
        return RedirectToAction(nameof(Details), new { id = report.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var report = await _context.DailySiteReports
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
        if (report == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, report.ProjectId))
        {
            return Forbid();
        }

        var existingPhotos = await _context.DailySiteReportPhotos
            .AsNoTracking()
            .Where(p => p.DailySiteReportId == id)
            .OrderBy(p => p.Id)
            .Select(p => new DailySiteReportPhotoItemViewModel
            {
                Id = p.Id,
                FilePath = p.FilePath,
                Caption = p.Caption
            })
            .ToListAsync();

        return View(new DailySiteReportFormViewModel
        {
            Id = report.Id,
            ProjectId = report.ProjectId,
            ReportDate = report.ReportDate,
            WorkCompleted = report.WorkCompleted,
            WorkersPresentCount = report.WorkersPresentCount,
            MaterialsConsumedSummary = report.MaterialsConsumedSummary,
            ChallengesEncountered = report.ChallengesEncountered,
            PlannedNextDayWork = report.PlannedNextDayWork,
            Projects = await LoadProjectsAsync(userId, isAdmin, excludeCancelled: true),
            ExistingPhotos = existingPhotos
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DailySiteReportFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var report = await _context.DailySiteReports.FirstOrDefaultAsync(r => r.Id == id);
        if (report == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, report.ProjectId) ||
            !await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, model.ProjectId))
        {
            return Forbid();
        }

        var newlyUploaded = new List<string>();
        if (ModelState.IsValid && model.Photos != null)
        {
            foreach (var file in model.Photos.Where(f => f != null && f.Length > 0))
            {
                var upload = await _fileUploadService.SaveEvidenceFileAsync(file, "reports", allowPdf: false);
                if (!upload.Success)
                {
                    ModelState.AddModelError(nameof(model.Photos), upload.ErrorMessage ?? "Invalid photo upload.");
                    break;
                }

                if (!string.IsNullOrWhiteSpace(upload.RelativePath))
                {
                    newlyUploaded.Add(upload.RelativePath);
                }
            }
        }

        if (!ModelState.IsValid)
        {
            model.Projects = await LoadProjectsAsync(userId, isAdmin, excludeCancelled: true);
            model.ExistingPhotos = await _context.DailySiteReportPhotos
                .AsNoTracking()
                .Where(p => p.DailySiteReportId == id)
                .Select(p => new DailySiteReportPhotoItemViewModel { Id = p.Id, FilePath = p.FilePath, Caption = p.Caption })
                .ToListAsync();
            return View(model);
        }

        report.ProjectId = model.ProjectId;
        report.ReportDate = model.ReportDate.Date;
        report.WorkCompleted = model.WorkCompleted.Trim();
        report.WorkersPresentCount = model.WorkersPresentCount;
        report.MaterialsConsumedSummary = string.IsNullOrWhiteSpace(model.MaterialsConsumedSummary) ? null : model.MaterialsConsumedSummary.Trim();
        report.ChallengesEncountered = string.IsNullOrWhiteSpace(model.ChallengesEncountered) ? null : model.ChallengesEncountered.Trim();
        report.PlannedNextDayWork = string.IsNullOrWhiteSpace(model.PlannedNextDayWork) ? null : model.PlannedNextDayWork.Trim();

        var caption = string.IsNullOrWhiteSpace(model.PhotoCaption) ? null : model.PhotoCaption.Trim();
        foreach (var path in newlyUploaded)
        {
            _context.DailySiteReportPhotos.Add(new DailySiteReportPhoto
            {
                DailySiteReportId = report.Id,
                FilePath = path,
                Caption = caption
            });
        }

        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            userId,
            "Update",
            "DailySiteReport",
            report.Id,
            $"Updated daily site report #{report.Id} (+{newlyUploaded.Count} new photo(s)).");

        TempData["Success"] = "Daily Site Report updated.";
        return RedirectToAction(nameof(Details), new { id = report.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePhoto(int id, int photoId)
    {
        var report = await _context.DailySiteReports
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
        if (report == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), report.ProjectId))
        {
            return Forbid();
        }

        var photo = await _context.DailySiteReportPhotos
            .FirstOrDefaultAsync(p => p.Id == photoId && p.DailySiteReportId == id);
        if (photo != null)
        {
            _context.SoftDelete(photo, userId);
            await _context.SaveChangesAsync();

            await _auditService.RecordAsync(
                userId,
                "RemovePhoto",
                "DailySiteReportPhoto",
                photo.Id,
                $"Removed photo #{photo.Id} from daily site report #{id}.");
        }

        TempData["Success"] = "Report photo removed.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var report = await _context.DailySiteReports
            .AsNoTracking()
            .Include(r => r.Project)
            .Include(r => r.RecordedBy)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (report == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), report.ProjectId))
        {
            return Forbid();
        }

        var photos = await _context.DailySiteReportPhotos
            .AsNoTracking()
            .Where(p => p.DailySiteReportId == id)
            .Select(p => new DailySiteReportPhotoItemViewModel { Id = p.Id, FilePath = p.FilePath, Caption = p.Caption })
            .ToListAsync();

        return View(new DailySiteReportDetailsViewModel
        {
            Report = report,
            ProjectName = report.Project?.ProjectName ?? $"Project #{report.ProjectId}",
            RecordedByName = report.RecordedBy?.FullName ?? "System",
            Photos = photos
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var report = await _context.DailySiteReports.FirstOrDefaultAsync(r => r.Id == id);
        if (report == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), report.ProjectId))
        {
            return Forbid();
        }

        var photos = await _context.DailySiteReportPhotos
            .Where(p => p.DailySiteReportId == id)
            .ToListAsync();
        foreach (var photo in photos)
        {
            _context.SoftDelete(photo, userId);
        }

        _context.SoftDelete(report, userId);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            userId,
            "Delete",
            "DailySiteReport",
            report.Id,
            $"Soft-deleted daily site report #{report.Id} and {photos.Count} attached photo(s).");

        TempData["Success"] = "Daily Site Report removed.";
        return RedirectToAction(nameof(Index));
    }
}
