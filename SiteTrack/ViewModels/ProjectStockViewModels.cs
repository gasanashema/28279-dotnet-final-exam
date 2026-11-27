using System.ComponentModel.DataAnnotations;

namespace SiteTrack.ViewModels;

public class ProjectStockItemViewModel
{
    public int StockId { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int MaterialId { get; set; }
    public string MaterialName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal QuantityAvailable { get; set; }
    public decimal MinimumQuantity { get; set; }
    public decimal AverageUnitPrice { get; set; }
    public decimal StockValue { get; set; }
    public bool IsLowStock => QuantityAvailable < MinimumQuantity;
}

public class ProjectStockIndexViewModel
{
    public int? ProjectId { get; set; }
    public bool NeedsReorder { get; set; }
    public string? Search { get; set; }
    public bool CanAdjustStock { get; set; }
    public int TotalItemsCount { get; set; }
    public int LowStockCount { get; set; }
    public decimal TotalInventoryValue { get; set; }
    public List<SelectItemOption> Projects { get; set; } = new();
    public List<ProjectStockItemViewModel> Items { get; set; } = new();
}

public class EditThresholdViewModel
{
    public int StockId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal QuantityAvailable { get; set; }

    [Required]
    [Range(0, 999999999.99, ErrorMessage = "Minimum threshold must be non-negative.")]
    [Display(Name = "Minimum Reorder Threshold")]
    public decimal MinimumQuantity { get; set; }
}

public class AdjustStockViewModel
{
    public int StockId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal CurrentQuantity { get; set; }
    public decimal AverageUnitPrice { get; set; }

    [Required(ErrorMessage = "Enter a positive or negative quantity delta.")]
    [Display(Name = "Quantity Adjustment (+/-)")]
    public decimal QuantityDelta { get; set; }

    [Required(ErrorMessage = "Adjustment reason is required for the audit trail.")]
    [StringLength(500)]
    [Display(Name = "Adjustment Reason")]
    public string Reason { get; set; } = string.Empty;
}
