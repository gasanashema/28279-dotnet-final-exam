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
public class TasksController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;
    private readonly ITaskService _taskService;
    private readonly IAuditService _auditService;
    private readonly IPermissionService _permissionService;

    public TasksController(
        SiteTrackDbContext context,
        IProjectScopeService projectScopeService,
        ITaskService taskService,
        IAuditService auditService,
        IPermissionService? permissionService = null)
    {
        _context = context;
        _projectScopeService = projectScopeService;
        _taskService = taskService;
        _auditService = auditService;
        _permissionService = permissionService ?? new PermissionService(context, auditService);
    }

    private int GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private string GetCurrentRole()
        => User.FindFirstValue(ClaimTypes.Role) ?? "SiteManager";

    private async Task<bool> CanManageTasksAsync()
    {
        var userId = GetCurrentUserId();
        return userId > 0 && await _permissionService.HasPermissionAsync(
            userId,
            GetCurrentRole(),
            PermissionCatalog.CanManageTasks);
    }

    private async Task PopulateDropdownsAsync(TaskFormViewModel model, int userId, bool isAdmin)
    {
        model.Projects = await _projectScopeService
            .ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin)
            .Where(p => p.Status != "Cancelled")
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = p.ProjectName })
            .ToListAsync();

        model.Assignees = await _context.Users
            .AsNoTracking()
            .Where(u => u.Status == "Active")
            .OrderBy(u => u.FullName)
            .Select(u => new SelectItemOption { Id = u.Id, Label = $"{u.FullName} ({u.Role})" })
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        int? projectId,
        string? status,
        string? priority,
        bool myTasks = false,
        bool overdueOnly = false,
        string? search = null)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var accessibleIds = await _projectScopeService.GetAccessibleProjectIdsAsync(userId, isAdmin);

        var query = _context.ProjectTasks
            .AsNoTracking()
            .Where(t => accessibleIds.Contains(t.ProjectId));

        if (projectId.HasValue && projectId.Value > 0)
        {
            if (!accessibleIds.Contains(projectId.Value))
            {
                return Forbid();
            }

            query = query.Where(t => t.ProjectId == projectId.Value);
        }

        if (myTasks)
        {
            query = query.Where(t => t.AssignedToUserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(priority) && TaskService.AllowedPriorities.Contains(priority))
        {
            query = query.Where(t => t.Priority == priority);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(t =>
                t.Title.ToLower().Contains(term) ||
                (t.Description != null && t.Description.ToLower().Contains(term)));
        }

        var today = DateTime.UtcNow.Date;
        if (overdueOnly)
        {
            query = query.Where(t => t.Status != "Completed" && t.DueDate < today);
        }
        else if (!string.IsNullOrWhiteSpace(status))
        {
            if (string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(t => t.Status != "Completed" && t.DueDate < today);
            }
            else if (TaskService.AllowedStatuses.Contains(status))
            {
                query = query.Where(t => t.Status == status);
            }
        }

        var tasks = await query
            .Include(t => t.Project)
            .Include(t => t.AssignedToUser)
            .OrderBy(t => t.Status == "Completed" ? 1 : 0)
            .ThenBy(t => t.DueDate)
            .ToListAsync();

        var mapped = tasks.Select(t =>
        {
            var state = _taskService.GetDeadlineState(t);
            return new ProjectTaskListItemViewModel
            {
                Id = t.Id,
                ProjectId = t.ProjectId,
                ProjectName = t.Project?.ProjectName ?? $"Project #{t.ProjectId}",
                AssignedToUserId = t.AssignedToUserId,
                AssignedToName = t.AssignedToUser?.FullName ?? "Unassigned",
                Title = t.Title,
                Priority = t.Priority,
                StartDate = t.StartDate,
                DueDate = t.DueDate,
                Status = t.Status,
                CompletionPercentage = t.CompletionPercentage,
                IsOverdue = state == TaskDeadlineState.Overdue,
                IsDueSoon = state == TaskDeadlineState.Approaching
            };
        }).ToList();

        var projects = await _projectScopeService
            .ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin)
            .OrderBy(p => p.ProjectName)
            .Select(p => new SelectItemOption { Id = p.Id, Label = p.ProjectName })
            .ToListAsync();

        return View(new TasksIndexViewModel
        {
            ProjectId = projectId,
            StatusFilter = status,
            PriorityFilter = priority,
            MyTasks = myTasks,
            OverdueOnly = overdueOnly,
            Search = search,
            CanManageTasks = await CanManageTasksAsync(),
            OpenCount = mapped.Count(m => m.Status != "Completed"),
            DueSoonCount = mapped.Count(m => m.IsDueSoon),
            OverdueCount = mapped.Count(m => m.IsOverdue),
            CompletedCount = mapped.Count(m => m.Status == "Completed"),
            Projects = projects,
            Tasks = mapped
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var task = await _context.ProjectTasks
            .AsNoTracking()
            .Include(t => t.Project)
            .Include(t => t.AssignedToUser)
            .Include(t => t.CreatedBy)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (task == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), task.ProjectId))
        {
            return Forbid();
        }

        var state = _taskService.GetDeadlineState(task);
        return View(new TaskDetailsViewModel
        {
            Task = task,
            ProjectName = task.Project?.ProjectName ?? $"Project #{task.ProjectId}",
            AssignedToName = task.AssignedToUser?.FullName ?? "Unassigned",
            CreatedByName = task.CreatedBy?.FullName ?? "System",
            IsOverdue = state == TaskDeadlineState.Overdue,
            IsDueSoon = state == TaskDeadlineState.Approaching,
            CanManageTasks = await CanManageTasksAsync()
        });
    }

    [HttpGet]
    [RequirePermission(PermissionCatalog.CanManageTasks)]
    public async Task<IActionResult> Create(int? projectId)
    {
        var vm = new TaskFormViewModel
        {
            ProjectId = projectId ?? 0,
            StartDate = DateTime.UtcNow.Date,
            DueDate = DateTime.UtcNow.Date.AddDays(5),
            Priority = "Medium",
            Status = "Pending"
        };
        await PopulateDropdownsAsync(vm, GetCurrentUserId(), User.IsInRole("Admin"));
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCatalog.CanManageTasks)]
    public async Task<IActionResult> Create(TaskFormViewModel model)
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

        if (!TaskService.AllowedPriorities.Contains(model.Priority))
        {
            ModelState.AddModelError(nameof(model.Priority), "Select a valid priority.");
        }

        if (!TaskService.AllowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Select a valid status.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        var task = new ProjectTask
        {
            ProjectId = model.ProjectId,
            AssignedToUserId = model.AssignedToUserId,
            Title = model.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            Priority = model.Priority,
            StartDate = model.StartDate.Date,
            DueDate = model.DueDate.Date,
            Status = model.Status,
            CompletionPercentage = model.Status == "Completed" ? 100 : model.CompletionPercentage,
            CreatedById = userId
        };

        _context.ProjectTasks.Add(task);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            userId,
            "Create",
            "ProjectTask",
            task.Id,
            $"Created task '{task.Title}' (Due {task.DueDate:yyyy-MM-dd}, Priority {task.Priority}).");

        await _taskService.NotifyForTaskIfDueOrOverdueAsync(task);

        TempData["Success"] = $"Task '{task.Title}' assigned cleanly.";
        return RedirectToAction(nameof(Details), new { id = task.Id });
    }

    [HttpGet]
    [RequirePermission(PermissionCatalog.CanManageTasks)]
    public async Task<IActionResult> Edit(int id)
    {
        var task = await _context.ProjectTasks
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);
        if (task == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, task.ProjectId))
        {
            return Forbid();
        }

        var vm = new TaskFormViewModel
        {
            Id = task.Id,
            ProjectId = task.ProjectId,
            AssignedToUserId = task.AssignedToUserId,
            Title = task.Title,
            Description = task.Description,
            Priority = task.Priority,
            StartDate = task.StartDate,
            DueDate = task.DueDate,
            Status = task.Status,
            CompletionPercentage = task.CompletionPercentage
        };
        await PopulateDropdownsAsync(vm, userId, isAdmin);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCatalog.CanManageTasks)]
    public async Task<IActionResult> Edit(int id, TaskFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var task = await _context.ProjectTasks.FirstOrDefaultAsync(t => t.Id == id);
        if (task == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, task.ProjectId) ||
            !await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, model.ProjectId))
        {
            return Forbid();
        }

        if (!TaskService.AllowedPriorities.Contains(model.Priority))
        {
            ModelState.AddModelError(nameof(model.Priority), "Select a valid priority.");
        }

        if (!TaskService.AllowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Select a valid status.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model, userId, isAdmin);
            return View(model);
        }

        task.ProjectId = model.ProjectId;
        task.AssignedToUserId = model.AssignedToUserId;
        task.Title = model.Title.Trim();
        task.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        task.Priority = model.Priority;
        task.StartDate = model.StartDate.Date;
        task.DueDate = model.DueDate.Date;
        task.Status = model.Status;
        task.CompletionPercentage = model.Status == "Completed" ? 100 : model.CompletionPercentage;

        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            userId,
            "Update",
            "ProjectTask",
            task.Id,
            $"Updated task '{task.Title}' ({task.Status}, {task.CompletionPercentage}%, Due {task.DueDate:yyyy-MM-dd}).");

        await _taskService.NotifyForTaskIfDueOrOverdueAsync(task);

        TempData["Success"] = $"Task '{task.Title}' updated.";
        return RedirectToAction(nameof(Details), new { id = task.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickComplete(int id)
    {
        var task = await _context.ProjectTasks.FirstOrDefaultAsync(t => t.Id == id);
        if (task == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), task.ProjectId))
        {
            return Forbid();
        }

        if (string.Equals(task.Status, "Completed", StringComparison.OrdinalIgnoreCase))
        {
            task.Status = "InProgress";
            if (task.CompletionPercentage >= 100)
            {
                task.CompletionPercentage = 50;
            }
        }
        else
        {
            task.Status = "Completed";
            task.CompletionPercentage = 100;
        }

        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            userId,
            "QuickComplete",
            "ProjectTask",
            task.Id,
            $"Toggled task '{task.Title}' to '{task.Status}' ({task.CompletionPercentage}%).");

        TempData["Success"] = $"Task '{task.Title}' updated to {task.Status}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCatalog.CanManageTasks)]
    public async Task<IActionResult> CheckDeadlines()
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        IReadOnlyList<int>? scopedIds = isAdmin
            ? null
            : await _projectScopeService.GetAccessibleProjectIdsAsync(userId, false);

        var count = await _taskService.ScanAndNotifyUpcomingAndOverdueTasksAsync(scopedIds);
        TempData["Success"] = $"Deadline check complete: dispatched {count} task deadline/overdue alert(s).";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequirePermission(PermissionCatalog.CanManageTasks)]
    public async Task<IActionResult> Delete(int id)
    {
        var task = await _context.ProjectTasks
            .AsNoTracking()
            .Include(t => t.Project)
            .Include(t => t.AssignedToUser)
            .Include(t => t.CreatedBy)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (task == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(GetCurrentUserId(), User.IsInRole("Admin"), task.ProjectId))
        {
            return Forbid();
        }

        var state = _taskService.GetDeadlineState(task);
        return View(new TaskDetailsViewModel
        {
            Task = task,
            ProjectName = task.Project?.ProjectName ?? $"Project #{task.ProjectId}",
            AssignedToName = task.AssignedToUser?.FullName ?? "Unassigned",
            CreatedByName = task.CreatedBy?.FullName ?? "System",
            IsOverdue = state == TaskDeadlineState.Overdue,
            IsDueSoon = state == TaskDeadlineState.Approaching
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCatalog.CanManageTasks)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var task = await _context.ProjectTasks.FirstOrDefaultAsync(t => t.Id == id);
        if (task == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        if (!await _projectScopeService.HasProjectAccessAsync(userId, User.IsInRole("Admin"), task.ProjectId))
        {
            return Forbid();
        }

        _context.SoftDelete(task, userId);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            userId,
            "Delete",
            "ProjectTask",
            task.Id,
            $"Soft-deleted task '{task.Title}'.");

        TempData["Success"] = $"Task '{task.Title}' removed.";
        return RedirectToAction(nameof(Index));
    }
}
