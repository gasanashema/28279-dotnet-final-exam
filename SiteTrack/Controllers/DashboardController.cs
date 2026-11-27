using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly SiteTrackDbContext _context;

    public DashboardController(SiteTrackDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var isAdmin = User.IsInRole("Admin");
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId);

        var projectsQuery = _context.Projects.AsNoTracking();
        if (!isAdmin)
        {
            var assignedProjectIds = await _context.ProjectManagers
                .AsNoTracking()
                .Where(pm => pm.UserId == currentUserId && pm.Status == "Active")
                .Select(pm => pm.ProjectId)
                .ToListAsync();

            projectsQuery = projectsQuery.Where(p => assignedProjectIds.Contains(p.Id));
        }

        var projects = await projectsQuery
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id,
                p.ProjectName,
                p.Location,
                p.Status,
                Budget = p.Budget ?? 0m,
                p.ExpectedEndDate
            })
            .ToListAsync();

        var projectIds = projects.Select(p => p.Id).ToList();

        var purchasesByProject = await _context.MaterialPurchases
            .AsNoTracking()
            .Where(mp => projectIds.Contains(mp.ProjectId))
            .GroupBy(mp => mp.ProjectId)
            .Select(g => new { ProjectId = g.Key, Total = g.Sum(x => x.TotalPrice) })
            .ToDictionaryAsync(x => x.ProjectId, x => x.Total);

        var laborByProject = await _context.WorkerPayments
            .AsNoTracking()
            .Where(wp => projectIds.Contains(wp.ProjectId))
            .GroupBy(wp => wp.ProjectId)
            .Select(g => new { ProjectId = g.Key, Total = g.Sum(x => x.AmountOwed) })
            .ToDictionaryAsync(x => x.ProjectId, x => x.Total);

        var latestProgressByProject = await _context.ProjectActivities
            .AsNoTracking()
            .Where(a => projectIds.Contains(a.ProjectId))
            .GroupBy(a => a.ProjectId)
            .Select(g => new
            {
                ProjectId = g.Key,
                Progress = g.OrderByDescending(a => a.ActivityDate).ThenByDescending(a => a.Id)
                    .Select(a => a.ProgressPercentage)
                    .FirstOrDefault()
            })
            .ToDictionaryAsync(x => x.ProjectId, x => x.Progress);

        var stocks = await _context.ProjectMaterialStocks
            .AsNoTracking()
            .Where(s => projectIds.Contains(s.ProjectId))
            .Select(s => new DashboardStockItem
            {
                ProjectName = s.Project!.ProjectName,
                MaterialName = s.Material!.MaterialName,
                Unit = s.Material.Unit,
                QuantityAvailable = s.QuantityAvailable,
                MinimumQuantity = s.MinimumQuantity,
                AverageUnitPrice = s.AverageUnitPrice
            })
            .ToListAsync();

        var recentMovements = await _context.MaterialStockMovements
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(m => projectIds.Contains(m.ProjectId))
            .OrderByDescending(m => m.MovementDate)
            .ThenByDescending(m => m.Id)
            .Take(6)
            .Select(m => new DashboardMovementItem
            {
                MovementType = m.MovementType,
                MaterialName = m.Material != null ? m.Material.MaterialName : $"Material #{m.MaterialId}",
                ProjectName = m.Project != null ? m.Project.ProjectName : $"Project #{m.ProjectId}",
                Quantity = m.Quantity,
                TotalPrice = m.TotalPrice,
                MovementDate = m.MovementDate
            })
            .ToListAsync();

        var today = DateTime.UtcNow.Date;
        var allTasks = await _context.ProjectTasks
            .AsNoTracking()
            .Where(t => projectIds.Contains(t.ProjectId) && t.Status != "Completed")
            .OrderBy(t => t.DueDate)
            .Select(t => new DashboardTaskItem
            {
                Title = t.Title,
                ProjectName = t.Project!.ProjectName,
                Priority = t.Priority,
                Status = t.Status,
                DueDate = t.DueDate,
                CompletionPercentage = t.CompletionPercentage,
                IsOverdue = t.DueDate < today
            })
            .ToListAsync();

        var pendingPayments = await _context.WorkerPayments
            .AsNoTracking()
            .Where(wp => projectIds.Contains(wp.ProjectId) && wp.PaymentStatus == "Pending")
            .OrderByDescending(wp => wp.WorkDate)
            .Select(wp => new DashboardPaymentItem
            {
                WorkerName = wp.Worker!.FullName,
                ProjectName = wp.Project!.ProjectName,
                WorkDate = wp.WorkDate,
                AmountOwed = wp.AmountOwed,
                PaymentStatus = wp.PaymentStatus
            })
            .ToListAsync();

        var activeWorkersCount = await _context.SiteWorkers
            .AsNoTracking()
            .CountAsync(w => w.Status == "Active");

        var notifQuery = _context.NotificationLogs.AsNoTracking();
        if (!isAdmin)
        {
            notifQuery = notifQuery.Where(n => n.UserId == currentUserId);
        }

        var recentNotifs = await notifQuery
            .OrderByDescending(n => n.CreatedAt)
            .Take(5)
            .Select(n => new DashboardNotificationItem
            {
                EventType = n.EventType,
                Message = n.Message,
                Status = n.Status,
                CreatedAt = n.CreatedAt,
                IsRead = n.IsRead
            })
            .ToListAsync();

        var projectSummaries = projects.Select(p =>
        {
            var mat = purchasesByProject.GetValueOrDefault(p.Id);
            var lab = laborByProject.GetValueOrDefault(p.Id);
            var prog = latestProgressByProject.GetValueOrDefault(p.Id);
            return new DashboardProjectSummary
            {
                Id = p.Id,
                ProjectName = p.ProjectName,
                Location = p.Location,
                Status = p.Status,
                Budget = p.Budget,
                TotalSpent = mat + lab,
                LatestProgress = prog,
                ExpectedEndDate = p.ExpectedEndDate
            };
        }).ToList();

        var lowStockCount = stocks.Count(s => s.IsLow);
        var overdueCount = allTasks.Count(t => t.IsOverdue);

        // Compute operational health score (0-100) from stock health, overdue tasks, and pending payouts.
        var healthScore = 100 - Math.Min(30, lowStockCount * 10) - Math.Min(35, overdueCount * 12) - Math.Min(15, pendingPayments.Count * 3);
        healthScore = Math.Clamp(healthScore, 20, 100);

        var alerts = new List<string>();
        if (lowStockCount > 0)
        {
            alerts.Add($"{lowStockCount} material stock item(s) below minimum reorder threshold.");
        }
        if (pendingPayments.Count > 0)
        {
            alerts.Add($"{pendingPayments.Count} daily worker payment(s) awaiting settlement ({pendingPayments.Sum(p => p.AmountOwed):N0} RWF).");
        }
        if (overdueCount > 0)
        {
            alerts.Add($"{overdueCount} project task(s) past due date require attention.");
        }
        if (alerts.Count == 0)
        {
            alerts.Add("All active sites, stock thresholds, and task deadlines are on track.");
        }

        var vm = new DashboardViewModel
        {
            UserFullName = User.Identity?.Name ?? "Team Member",
            UserRole = isAdmin ? "Administrator" : "Site Manager",
            IsAdmin = isAdmin,
            ActiveProjectsCount = projects.Count(p => p.Status == "Ongoing" || p.Status == "Planning"),
            TotalProjectsCount = projects.Count,
            TotalBudget = projects.Sum(p => p.Budget),
            TotalMaterialSpend = purchasesByProject.Values.Sum(),
            TotalLaborSpend = laborByProject.Values.Sum(),
            PendingLaborAmount = pendingPayments.Sum(p => p.AmountOwed),
            PendingPaymentsCount = pendingPayments.Count,
            LowStockItemsCount = lowStockCount,
            OpenTasksCount = allTasks.Count,
            OverdueTasksCount = overdueCount,
            ActiveWorkersCount = activeWorkersCount,
            SiteHealthScore = healthScore,
            Projects = projectSummaries,
            LowStockWatchlist = stocks.OrderBy(s => s.IsLow ? 0 : 1).ThenBy(s => s.QuantityAvailable).Take(6).ToList(),
            RecentMovements = recentMovements,
            UpcomingTasks = allTasks.Take(5).ToList(),
            PendingPayments = pendingPayments.Take(5).ToList(),
            RecentNotifications = recentNotifs,
            SmartAlerts = alerts
        };

        return View(vm);
    }
}
