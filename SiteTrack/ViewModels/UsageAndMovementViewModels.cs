using System.ComponentModel.DataAnnotations;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class MaterialUsageListItemViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int MaterialId { get; set; }
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal QuantityUsed { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalCost { get; set; }
    public DateTime UsageDate { get; set; }
    public string ActivityDescription { get; set; } = string.Empty;
    public string RecordedByName { get; set; } = string.Empty;
}

public class MaterialUsageIndexViewModel
{
    public int? ProjectId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Search { get; set; }
    public decimal TotalFilteredCost { get; set; }
    public List<SelectItemOption> Projects { get; set; } = new();
    public List<MaterialUsageListItemViewModel> Usages { get; set; } = new();
}

public class MaterialUsageFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Project is required.")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Material is required.")]
    [Display(Name = "Material")]
    public int MaterialId { get; set; }

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Quantity used must be greater than zero.")]
    [Display(Name = "Quantity Used")]
    public decimal QuantityUsed { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Usage Date")]
    public DateTime UsageDate { get; set; } = DateTime.UtcNow.Date;

    [Required(ErrorMessage = "Activity description is required.")]
    [StringLength(1000)]
    [Display(Name = "Site Activity Description")]
    public string ActivityDescription { get; set; } = string.Empty;

    public List<SelectItemOption> Projects { get; set; } = new();
    public List<SelectItemOption> Materials { get; set; } = new();
}

public class MaterialUsageDetailsViewModel
{
    public MaterialUsage Usage { get; set; } = null!;
    public string ProjectName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string RecordedByName { get; set; } = string.Empty;
    public decimal RemainingStockQuantity { get; set; }
}

public class StockMovementListItemViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int MaterialId { get; set; }
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string MovementType { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public DateTime MovementDate { get; set; }
    public string? Description { get; set; }
    public string? ReferenceType { get; set; }
    public int? ReferenceId { get; set; }
    public string RecordedByName { get; set; } = string.Empty;
}

public class StockMovementsIndexViewModel
{
    public int? ProjectId { get; set; }
    public int? MaterialId { get; set; }
    public string? MovementType { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Search { get; set; }
    public List<SelectItemOption> Projects { get; set; } = new();
    public List<SelectItemOption> Materials { get; set; } = new();
    public List<StockMovementListItemViewModel> Movements { get; set; } = new();
}
