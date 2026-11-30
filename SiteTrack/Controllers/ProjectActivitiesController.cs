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
public class ProjectActivitiesController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;
    private readonly IAuditService _auditService;

    public ProjectActivitiesController(
        SiteTrackDbContext context,
        IProjectScopeService projectScopeService,
        IAuditService auditService)
    {
        _context = context;
        _projectScopeService = projectScopeService;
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

        var query = _context.ProjectActivities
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

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(a => a.ActivityDate >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date;
            query = query.Where(a => a.ActivityDate <= end);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(a =>
                a.ActivityTitle.ToLower().Contains(term) ||
                (a.ActivityDescription != null && a.ActivityDescription.ToLower().Contains(term)));
        }

        var items = await query
            .OrderByDescending(a => a.ActivityDate)
            .ThenByDescending(a => a.Id)
            .Select(a => new ProjectActivityListItemViewModel
            {
                Id = a.Id,
                ProjectId = a.ProjectId,
                ProjectName = a.Project != null ? a.Project.ProjectName : $"Project #{a.ProjectId}",
                ActivityTitle = a.ActivityTitle,
                ActivityDescription = a.ActivityDescription,
                ActivityDate = a.ActivityDate,
                ProgressPercentage = a.ProgressPercentage,
                RecordedByName = a.RecordedBy != null ? a.RecordedBy.FullName : "System"
            })
            .ToListAsync();

        return View(new ProjectActivitiesIndexViewModel
        {
            ProjectId = projectId,
            FromDate = fromDate,
            ToDate = toDate,
            Search = search,
            Projects = await LoadProjectsAsync(userId, isAdmin),
            Activities = items
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var activity = await _context.ProjectActivities
            .AsNoTracking()
            .Include(a => a.Project)
            .Include(a => a.RecordedBy)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), activity.ProjectId))
        {
            return Forbid();
        }

        return View(new ProjectActivityDetailsViewModel
        {
            Activity = activity,
            ProjectName = activity.Project?.ProjectName ?? $"Project #{activity.ProjectId}",
            RecordedByName = activity.RecordedBy?.FullName ?? "System"
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? projectId)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        return View(new ProjectActivityFormViewModel
        {
            ProjectId = projectId ?? 0,
            ActivityDate = DateTime.UtcNow.Date,
            Projects = await LoadProjectsAsync(userId, isAdmin, excludeCancelled: true)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProjectActivityFormViewModel model)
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
            model.Projects = await LoadProjectsAsync(userId, isAdmin, excludeCancelled: true);
            return View(model);
        }

        var activity = new ProjectActivity
        {
            ProjectId = model.ProjectId,
            ActivityTitle = model.ActivityTitle.Trim(),
            ActivityDescription = string.IsNullOrWhiteSpace(model.ActivityDescription) ? null : model.ActivityDescription.Trim(),
            ActivityDate = model.ActivityDate.Date,
            ProgressPercentage = model.ProgressPercentage,
            RecordedById = userId
        };

        _context.ProjectActivities.Add(activity);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            userId,
            "Create",
            "ProjectActivity",
            activity.Id,
            $"Logged site activity '{activity.ActivityTitle}' ({activity.ProgressPercentage}%) on project #{activity.ProjectId}.");

        TempData["Success"] = "Site activity progress recorded.";
        return RedirectToAction(nameof(Details), new { id = activity.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var activity = await _context.ProjectActivities
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, activity.ProjectId))
        {
            return Forbid();
        }

        return View(new ProjectActivityFormViewModel
        {
            Id = activity.Id,
            ProjectId = activity.ProjectId,
            ActivityTitle = activity.ActivityTitle,
            ActivityDescription = activity.ActivityDescription,
            ActivityDate = activity.ActivityDate,
            ProgressPercentage = activity.ProgressPercentage,
            Projects = await LoadProjectsAsync(userId, isAdmin, excludeCancelled: true)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProjectActivityFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var activity = await _context.ProjectActivities.FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, activity.ProjectId) ||
            !await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, model.ProjectId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.Projects = await LoadProjectsAsync(userId, isAdmin, excludeCancelled: true);
            return View(model);
        }

        activity.ProjectId = model.ProjectId;
        activity.ActivityTitle = model.ActivityTitle.Trim();
        activity.ActivityDescription = string.IsNullOrWhiteSpace(model.ActivityDescription) ? null : model.ActivityDescription.Trim();
        activity.ActivityDate = model.ActivityDate.Date;
        activity.ProgressPercentage = model.ProgressPercentage;

        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            userId,
            "Update",
            "ProjectActivity",
            activity.Id,
            $"Updated site activity '{activity.ActivityTitle}' ({activity.ProgressPercentage}%).");

        TempData["Success"] = "Site activity updated.";
        return RedirectToAction(nameof(Details), new { id = activity.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var activity = await _context.ProjectActivities
            .AsNoTracking()
            .Include(a => a.Project)
            .Include(a => a.RecordedBy)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), activity.ProjectId))
        {
            return Forbid();
        }

        return View(new ProjectActivityDetailsViewModel
        {
            Activity = activity,
            ProjectName = activity.Project?.ProjectName ?? $"Project #{activity.ProjectId}",
            RecordedByName = activity.RecordedBy?.FullName ?? "System"
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var activity = await _context.ProjectActivities.FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), activity.ProjectId))
        {
            return Forbid();
        }

        _context.SoftDelete(activity, userId);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            userId,
            "Delete",
            "ProjectActivity",
            activity.Id,
            $"Soft-deleted site activity '{activity.ActivityTitle}'.");

        TempData["Success"] = "Site activity removed.";
        return RedirectToAction(nameof(Index));
    }
}
