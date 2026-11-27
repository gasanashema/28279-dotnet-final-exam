namespace SiteTrack.ViewModels;

public class DashboardViewModel
{
    public string UserFullName { get; set; } = string.Empty;
    public string UserRole { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }

    // Top KPI metrics
    public int ActiveProjectsCount { get; set; }
    public int TotalProjectsCount { get; set; }
    public decimal TotalBudget { get; set; }
    public decimal TotalMaterialSpend { get; set; }
    public decimal TotalLaborSpend { get; set; }
    public decimal PendingLaborAmount { get; set; }
    public int PendingPaymentsCount { get; set; }
    public int LowStockItemsCount { get; set; }
    public int OpenTasksCount { get; set; }
    public int OverdueTasksCount { get; set; }
    public int ActiveWorkersCount { get; set; }

    public decimal TotalUtilizedSpend => TotalMaterialSpend + TotalLaborSpend;
    public decimal RemainingBudget => Math.Max(0m, TotalBudget - TotalUtilizedSpend);
    public int BudgetUtilizationPercent => TotalBudget > 0
        ? (int)Math.Min(100, Math.Round((TotalUtilizedSpend / TotalBudget) * 100m))
        : 0;

    public int SiteHealthScore { get; set; }

    public List<DashboardProjectSummary> Projects { get; set; } = new();
    public List<DashboardStockItem> LowStockWatchlist { get; set; } = new();
    public List<DashboardMovementItem> RecentMovements { get; set; } = new();
    public List<DashboardTaskItem> UpcomingTasks { get; set; } = new();
    public List<DashboardPaymentItem> PendingPayments { get; set; } = new();
    public List<DashboardNotificationItem> RecentNotifications { get; set; } = new();
    public List<string> SmartAlerts { get; set; } = new();
}

public class DashboardProjectSummary
{
    public int Id { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Budget { get; set; }
    public decimal TotalSpent { get; set; }
    public int LatestProgress { get; set; }
    public DateTime ExpectedEndDate { get; set; }
}

public class DashboardStockItem
{
    public string ProjectName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal QuantityAvailable { get; set; }
    public decimal MinimumQuantity { get; set; }
    public decimal AverageUnitPrice { get; set; }
    public bool IsLow => QuantityAvailable < MinimumQuantity;
}

public class DashboardMovementItem
{
    public string MovementType { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal TotalPrice { get; set; }
    public DateTime MovementDate { get; set; }
}

public class DashboardTaskItem
{
    public string Title { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public int CompletionPercentage { get; set; }
    public bool IsOverdue { get; set; }
}

public class DashboardPaymentItem
{
    public string WorkerName { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public DateTime WorkDate { get; set; }
    public decimal AmountOwed { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
}

public class DashboardNotificationItem
{
    public string EventType { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
}
