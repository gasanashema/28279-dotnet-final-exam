using System.ComponentModel.DataAnnotations;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class SelectItemOption
{
    public int Id { get; set; }
    public string Label { get; set; } = string.Empty;
}

public class MaterialPurchaseListItemViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int MaterialId { get; set; }
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public DateTime PurchaseDate { get; set; }
    public string RecordedByName { get; set; } = string.Empty;
}

public class MaterialPurchasesIndexViewModel
{
    public int? ProjectId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Search { get; set; }
    public decimal TotalFilteredValue { get; set; }
    public List<SelectItemOption> Projects { get; set; } = new();
    public List<MaterialPurchaseListItemViewModel> Purchases { get; set; } = new();
}

public class MaterialPurchaseFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Project is required.")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Material is required.")]
    [Display(Name = "Material")]
    public int MaterialId { get; set; }

    [Display(Name = "Directory Supplier (Optional)")]
    public int? SupplierId { get; set; }

    [StringLength(200)]
    [Display(Name = "Supplier Name")]
    public string? SupplierName { get; set; }

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Quantity must be greater than zero.")]
    public decimal Quantity { get; set; }

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Unit price must be greater than zero.")]
    [Display(Name = "Unit Price (RWF)")]
    public decimal UnitPrice { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Purchase Date")]
    public DateTime PurchaseDate { get; set; } = DateTime.UtcNow.Date;

    public List<SelectItemOption> Projects { get; set; } = new();
    public List<SelectItemOption> Materials { get; set; } = new();
    public List<SelectItemOption> Suppliers { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!SupplierId.HasValue && string.IsNullOrWhiteSpace(SupplierName))
        {
            yield return new ValidationResult(
                "Select a supplier from the directory or enter the supplier name.",
                new[] { nameof(SupplierName) });
        }
    }
}

public class MaterialPurchaseDetailsViewModel
{
    public MaterialPurchase Purchase { get; set; } = null!;
    public string ProjectName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string RecordedByName { get; set; } = string.Empty;
    public decimal CurrentStockQuantity { get; set; }
    public decimal CurrentAverageUnitPrice { get; set; }
}

public class MaterialPurchaseDeleteViewModel
{
    public MaterialPurchase Purchase { get; set; } = null!;
    public string ProjectName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal CurrentStockQuantity { get; set; }
    public bool CanReverseSafely => CurrentStockQuantity >= Purchase.Quantity;
}
