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
public class ProjectsController : Controller
{
    public static readonly string[] AllowedStatuses = ["Planning", "Ongoing", "Completed", "Cancelled"];

    private readonly SiteTrackDbContext _context;
    private readonly IProjectScopeService _projectScopeService;
    private readonly IAuditService _auditService;
    private readonly IPermissionService _permissionService;

    public ProjectsController(
        SiteTrackDbContext context,
        IProjectScopeService projectScopeService,
        IAuditService auditService,
        IPermissionService? permissionService = null)
    {
        _context = context;
        _projectScopeService = projectScopeService;
        _auditService = auditService;
        _permissionService = permissionService ?? new PermissionService(context, auditService);
    }

    private int GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private string GetCurrentRole()
        => User.FindFirstValue(ClaimTypes.Role) ?? "SiteManager";

    private async Task<bool> CanManageProjectsAsync()
    {
        var userId = GetCurrentUserId();
        return userId > 0 && await _permissionService.HasPermissionAsync(
            userId,
            GetCurrentRole(),
            PermissionCatalog.CanManageProjects);
    }

    private async Task<(int StockMovementsCount, int PendingPaymentsCount)> GetBlockingDependenciesAsync(int projectId)
    {
        var stockMovementsCount = await _context.MaterialStockMovements
            .AsNoTracking()
            .CountAsync(m => m.ProjectId == projectId);

        var pendingPaymentsCount = await _context.WorkerPayments
            .AsNoTracking()
            .CountAsync(wp => wp.ProjectId == projectId && wp.PaymentStatus == "Pending");

        return (stockMovementsCount, pendingPaymentsCount);
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? status)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var query = _projectScopeService.ScopeProjects(_context.Projects.AsNoTracking(), userId, isAdmin);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.ProjectName.ToLower().Contains(term) ||
                p.Location.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(status) && AllowedStatuses.Contains(status))
        {
            query = query.Where(p => p.Status == status);
        }

        var projects = await query
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id,
                p.ProjectName,
                p.Location,
                p.Status,
                p.StartDate,
                p.ExpectedEndDate,
                p.Budget
            })
            .ToListAsync();

        var projectIds = projects.Select(p => p.Id).ToList();

        var managerCounts = await _context.ProjectManagers
            .AsNoTracking()
            .Where(pm => projectIds.Contains(pm.ProjectId) && pm.Status == "Active")
            .GroupBy(pm => pm.ProjectId)
            .Select(g => new { ProjectId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ProjectId, x => x.Count);

        var materialSpends = await _context.MaterialPurchases
            .AsNoTracking()
            .Where(mp => projectIds.Contains(mp.ProjectId))
            .GroupBy(mp => mp.ProjectId)
            .Select(g => new { ProjectId = g.Key, Total = g.Sum(x => x.TotalPrice) })
            .ToDictionaryAsync(x => x.ProjectId, x => x.Total);

        var laborSpends = await _context.WorkerPayments
            .AsNoTracking()
            .Where(wp => projectIds.Contains(wp.ProjectId) && wp.PaymentStatus == "Paid")
            .GroupBy(wp => wp.ProjectId)
            .Select(g => new { ProjectId = g.Key, Total = g.Sum(x => x.AmountPaid) })
            .ToDictionaryAsync(x => x.ProjectId, x => x.Total);

        var openTaskCounts = await _context.ProjectTasks
            .AsNoTracking()
            .Where(t => projectIds.Contains(t.ProjectId) && t.Status != "Completed")
            .GroupBy(t => t.ProjectId)
            .Select(g => new { ProjectId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ProjectId, x => x.Count);

        var vm = new ProjectIndexViewModel
        {
            Search = search,
            StatusFilter = status,
            CanManageProjects = await CanManageProjectsAsync(),
            Projects = projects.Select(p => new ProjectListItemViewModel
            {
                Id = p.Id,
                ProjectName = p.ProjectName,
                Location = p.Location,
                Status = p.Status,
                StartDate = p.StartDate,
                ExpectedEndDate = p.ExpectedEndDate,
                Budget = p.Budget,
                ActiveManagersCount = managerCounts.GetValueOrDefault(p.Id),
                MaterialSpend = materialSpends.GetValueOrDefault(p.Id),
                LaborSpend = laborSpends.GetValueOrDefault(p.Id),
                OpenTasksCount = openTaskCounts.GetValueOrDefault(p.Id)
            }).ToList()
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var project = await _context.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
        if (project == null)
        {
            return NotFound();
        }

        if (!await _projectScopeService.HasProjectAccessAsync(userId, isAdmin, id))
        {
            return Forbid();
        }

        var canManage = await CanManageProjectsAsync();

        var assignedManagers = await _context.ProjectManagers
            .AsNoTracking()
            .Where(pm => pm.ProjectId == id && pm.Status == "Active")
            .OrderBy(pm => pm.User!.FullName)
            .Select(pm => new AssignedManagerItemViewModel
            {
                AssignmentId = pm.Id,
                UserId = pm.UserId,
                FullName = pm.User!.FullName,
                Username = pm.User.Username,
                Email = pm.User.Email,
                AssignedDate = pm.AssignedDate,
                Status = pm.Status
            })
            .ToListAsync();

        var assignedIds = assignedManagers.Select(m => m.UserId).ToHashSet();

        var availableManagers = canManage
            ? await _context.Users
                .AsNoTracking()
                .Where(u => u.Role == "SiteManager" && u.Status == "Active" && !assignedIds.Contains(u.Id))
                .OrderBy(u => u.FullName)
                .Select(u => new AvailableManagerOptionViewModel
                {
                    UserId = u.Id,
                    FullName = u.FullName,
                    Username = u.Username
                })
                .ToListAsync()
            : new List<AvailableManagerOptionViewModel>();

        var materialSpend = await _context.MaterialPurchases
            .AsNoTracking()
            .Where(mp => mp.ProjectId == id)
            .SumAsync(mp => (decimal?)mp.TotalPrice) ?? 0m;

        var laborSpend = await _context.WorkerPayments
            .AsNoTracking()
            .Where(wp => wp.ProjectId == id && wp.PaymentStatus == "Paid")
            .SumAsync(wp => (decimal?)wp.AmountPaid) ?? 0m;

        var activeStockValue = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .Where(s => s.ProjectId == id)
            .SumAsync(s => (decimal?)(s.QuantityAvailable * s.AverageUnitPrice)) ?? 0m;

        var recentActivities = await _context.ProjectActivities
            .AsNoTracking()
            .Where(a => a.ProjectId == id)
            .OrderByDescending(a => a.ActivityDate)
            .Take(5)
            .Select(a => new ProjectActivitySummaryViewModel
            {
                Title = a.ActivityTitle,
                ActivityDate = a.ActivityDate,
                ProgressPercentage = a.ProgressPercentage
            })
            .ToListAsync();

        var recentTasks = await _context.ProjectTasks
            .AsNoTracking()
            .Where(t => t.ProjectId == id)
            .OrderBy(t => t.DueDate)
            .Take(5)
            .Select(t => new ProjectTaskSummaryViewModel
            {
                Title = t.Title,
                Priority = t.Priority,
                Status = t.Status,
                DueDate = t.DueDate,
                CompletionPercentage = t.CompletionPercentage
            })
            .ToListAsync();

        return View(new ProjectDetailsViewModel
        {
            Project = project,
            CanManageProjects = canManage,
            MaterialSpend = materialSpend,
            LaborSpend = laborSpend,
            ActiveStockValue = activeStockValue,
            AssignedManagers = assignedManagers,
            AvailableSiteManagers = availableManagers,
            RecentActivities = recentActivities,
            RecentTasks = recentTasks
        });
    }

    [HttpGet]
    [RequirePermission(PermissionCatalog.CanManageProjects)]
    public IActionResult Create()
    {
        return View(new ProjectFormViewModel
        {
            StartDate = DateTime.UtcNow.Date,
            ExpectedEndDate = DateTime.UtcNow.Date.AddMonths(6),
            Status = "Planning"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCatalog.CanManageProjects)]
    public async Task<IActionResult> Create(ProjectFormViewModel model)
    {
        if (!AllowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Select a valid project status.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var actorId = GetCurrentUserId();
        var project = new Project
        {
            ProjectName = model.ProjectName.Trim(),
            Location = model.Location.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            StartDate = model.StartDate.Date,
            ExpectedEndDate = model.ExpectedEndDate.Date,
            Status = model.Status,
            Budget = model.Budget,
            CreatedById = actorId
        };

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            actorId,
            "Create",
            "Project",
            project.Id,
            $"Created project '{project.ProjectName}' at '{project.Location}' ({project.Status}).");

        TempData["Success"] = $"Project '{project.ProjectName}' created successfully.";
        return RedirectToAction(nameof(Details), new { id = project.Id });
    }

    [HttpGet]
    [RequirePermission(PermissionCatalog.CanManageProjects)]
    public async Task<IActionResult> Edit(int id)
    {
        var project = await _context.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
        if (project == null)
        {
            return NotFound();
        }

        return View(new ProjectFormViewModel
        {
            Id = project.Id,
            ProjectName = project.ProjectName,
            Location = project.Location,
            Description = project.Description,
            StartDate = project.StartDate,
            ExpectedEndDate = project.ExpectedEndDate,
            Status = project.Status,
            Budget = project.Budget
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCatalog.CanManageProjects)]
    public async Task<IActionResult> Edit(int id, ProjectFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var project = await _context.Projects.FirstOrDefaultAsync(p => p.Id == id);
        if (project == null)
        {
            return NotFound();
        }

        if (!AllowedStatuses.Contains(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Select a valid project status.");
        }

        if (string.Equals(model.Status, "Cancelled", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(project.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
        {
            var (movements, pendingPayments) = await GetBlockingDependenciesAsync(id);
            if (movements > 0 || pendingPayments > 0)
            {
                ModelState.AddModelError(
                    nameof(model.Status),
                    $"Cannot cancel project '{project.ProjectName}' while {movements} stock movement(s) or {pendingPayments} pending worker payment(s) exist.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        project.ProjectName = model.ProjectName.Trim();
        project.Location = model.Location.Trim();
        project.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        project.StartDate = model.StartDate.Date;
        project.ExpectedEndDate = model.ExpectedEndDate.Date;
        project.Status = model.Status;
        project.Budget = model.Budget;

        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Update",
            "Project",
            project.Id,
            $"Updated project '{project.ProjectName}' ({project.Status}, Budget: {project.Budget?.ToString("N0") ?? "N/A"}).");

        TempData["Success"] = $"Project '{project.ProjectName}' updated.";
        return RedirectToAction(nameof(Details), new { id = project.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCatalog.CanManageProjects)]
    public async Task<IActionResult> AssignManager(int id, int userId)
    {
        var project = await _context.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
        if (project == null)
        {
            return NotFound();
        }

        var manager = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.Role == "SiteManager" && u.Status == "Active");
        if (manager == null)
        {
            TempData["Error"] = "Select an active Site Manager account to assign.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var existing = await _context.ProjectManagers
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(pm => pm.ProjectId == id && pm.UserId == userId);

        if (existing != null)
        {
            if (!existing.IsDeleted && existing.Status == "Active")
            {
                TempData["Error"] = $"{manager.FullName} is already assigned to this project.";
                return RedirectToAction(nameof(Details), new { id });
            }

            existing.IsDeleted = false;
            existing.DeletedAt = null;
            existing.DeletedById = null;
            existing.Status = "Active";
            existing.AssignedDate = DateTime.UtcNow.Date;
        }
        else
        {
            _context.ProjectManagers.Add(new ProjectManager
            {
                ProjectId = id,
                UserId = userId,
                AssignedDate = DateTime.UtcNow.Date,
                Status = "Active"
            });
        }

        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "AssignManager",
            "ProjectManager",
            id,
            $"Assigned Site Manager '{manager.FullName}' ({manager.Username}) to '{project.ProjectName}'.");

        TempData["Success"] = $"Assigned {manager.FullName} to {project.ProjectName}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCatalog.CanManageProjects)]
    public async Task<IActionResult> RemoveManager(int id, int assignmentId)
    {
        var assignment = await _context.ProjectManagers
            .Include(pm => pm.User)
            .Include(pm => pm.Project)
            .FirstOrDefaultAsync(pm => pm.Id == assignmentId && pm.ProjectId == id);
        if (assignment == null)
        {
            return NotFound();
        }

        var actorId = GetCurrentUserId();
        _context.SoftDelete(assignment, actorId);
        await _context.SaveChangesAsync();

        var managerName = assignment.User?.FullName ?? $"User #{assignment.UserId}";
        var projectName = assignment.Project?.ProjectName ?? $"Project #{id}";

        await _auditService.RecordAsync(
            actorId,
            "RemoveManager",
            "ProjectManager",
            id,
            $"Removed Site Manager '{managerName}' from '{projectName}'.");

        TempData["Success"] = $"Removed {managerName} from {projectName}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [RequirePermission(PermissionCatalog.CanManageProjects)]
    public async Task<IActionResult> Delete(int id)
    {
        var project = await _context.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
        if (project == null)
        {
            return NotFound();
        }

        var (movements, pendingPayments) = await GetBlockingDependenciesAsync(id);
        return View(new ProjectDeleteViewModel
        {
            Project = project,
            StockMovementsCount = movements,
            PendingPaymentsCount = pendingPayments
        });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [RequirePermission(PermissionCatalog.CanManageProjects)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var project = await _context.Projects.FirstOrDefaultAsync(p => p.Id == id);
        if (project == null)
        {
            return NotFound();
        }

        var (movements, pendingPayments) = await GetBlockingDependenciesAsync(id);
        if (movements > 0 || pendingPayments > 0)
        {
            var reason = $"Cannot delete project '{project.ProjectName}' because it has {movements} active stock movement(s) and {pendingPayments} pending worker payment(s).";
            ModelState.AddModelError(string.Empty, reason);
            TempData["Error"] = reason;

            return View("Delete", new ProjectDeleteViewModel
            {
                Project = project,
                StockMovementsCount = movements,
                PendingPaymentsCount = pendingPayments
            });
        }

        var actorId = GetCurrentUserId();
        var activeAssignments = await _context.ProjectManagers
            .Where(pm => pm.ProjectId == id)
            .ToListAsync();
        foreach (var assignment in activeAssignments)
        {
            _context.SoftDelete(assignment, actorId);
        }

        _context.SoftDelete(project, actorId);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            actorId,
            "Delete",
            "Project",
            project.Id,
            $"Soft-deleted project '{project.ProjectName}'.");

        TempData["Success"] = $"Project '{project.ProjectName}' removed.";
        return RedirectToAction(nameof(Index));
    }
}
