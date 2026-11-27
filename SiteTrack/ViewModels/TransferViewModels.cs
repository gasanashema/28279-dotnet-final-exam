using System.ComponentModel.DataAnnotations;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class MaterialTransferListItemViewModel
{
    public int Id { get; set; }
    public string SourceProjectName { get; set; } = string.Empty;
    public string DestinationProjectName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPriceSnapshot { get; set; }
    public decimal TotalValue { get; set; }
    public DateTime TransferDate { get; set; }
    public string RecordedByName { get; set; } = string.Empty;
}

public class MaterialTransfersIndexViewModel
{
    public int? ProjectId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Search { get; set; }
    public List<SelectItemOption> Projects { get; set; } = new();
    public List<MaterialTransferListItemViewModel> Transfers { get; set; } = new();
}

public class MaterialTransferFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Source project is required.")]
    [Display(Name = "Source Project")]
    public int SourceProjectId { get; set; }

    [Required(ErrorMessage = "Destination project is required.")]
    [Display(Name = "Destination Project")]
    public int DestinationProjectId { get; set; }

    [Required(ErrorMessage = "Material is required.")]
    [Display(Name = "Material")]
    public int MaterialId { get; set; }

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Transfer quantity must be greater than zero.")]
    public decimal Quantity { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Transfer Date")]
    public DateTime TransferDate { get; set; } = DateTime.UtcNow.Date;

    [StringLength(1000)]
    public string? Notes { get; set; }

    public List<SelectItemOption> SourceProjects { get; set; } = new();
    public List<SelectItemOption> DestinationProjects { get; set; } = new();
    public List<SelectItemOption> Materials { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SourceProjectId > 0 && DestinationProjectId > 0 && SourceProjectId == DestinationProjectId)
        {
            yield return new ValidationResult(
                "Source project and destination project must be different.",
                new[] { nameof(DestinationProjectId) });
        }
    }
}

public class MaterialTransferDetailsViewModel
{
    public MaterialTransfer Transfer { get; set; } = null!;
    public string SourceProjectName { get; set; } = string.Empty;
    public string DestinationProjectName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string RecordedByName { get; set; } = string.Empty;
    public decimal SourceRemainingQuantity { get; set; }
    public decimal DestinationNewQuantity { get; set; }
}
