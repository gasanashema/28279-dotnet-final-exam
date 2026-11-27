using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class MaterialWastageListItemViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int MaterialId { get; set; }
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal QuantityWasted { get; set; }
    public decimal EstimatedLossValue { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime WastageDate { get; set; }
    public string? EvidenceFilePath { get; set; }
    public string RecordedByName { get; set; } = string.Empty;
}

public class MaterialWastageIndexViewModel
{
    public int? ProjectId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Search { get; set; }
    public decimal TotalLossValue { get; set; }
    public List<SelectItemOption> Projects { get; set; } = new();
    public List<MaterialWastageListItemViewModel> Wastages { get; set; } = new();
}

public class MaterialWastageFormViewModel
{
    [Required(ErrorMessage = "Project is required.")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Material is required.")]
    [Display(Name = "Material")]
    public int MaterialId { get; set; }

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Wasted quantity must be greater than zero.")]
    [Display(Name = "Quantity Wasted")]
    public decimal QuantityWasted { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Incident Date")]
    public DateTime WastageDate { get; set; } = DateTime.UtcNow.Date;

    [Required(ErrorMessage = "Reason for material wastage is required.")]
    [StringLength(1000)]
    [Display(Name = "Wastage Reason")]
    public string Reason { get; set; } = string.Empty;

    [Display(Name = "Supporting Evidence (JPG, PNG, WEBP, PDF up to 5 MB)")]
    public IFormFile? EvidenceFile { get; set; }

    public List<SelectItemOption> Projects { get; set; } = new();
    public List<SelectItemOption> Materials { get; set; } = new();
}

public class MaterialWastageDetailsViewModel
{
    public MaterialWastage Wastage { get; set; } = null!;
    public string ProjectName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPriceSnapshot { get; set; }
    public decimal EstimatedLossValue { get; set; }
    public string RecordedByName { get; set; } = string.Empty;
    public decimal RemainingStockQuantity { get; set; }
    public bool IsPdfEvidence =>
        !string.IsNullOrWhiteSpace(Wastage.EvidenceFilePath) &&
        Wastage.EvidenceFilePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);
}
