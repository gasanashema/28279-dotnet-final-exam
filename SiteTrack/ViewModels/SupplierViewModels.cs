using System.ComponentModel.DataAnnotations;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class SuppliersIndexViewModel
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public List<SupplierListItemViewModel> Suppliers { get; set; } = new();
}

public class SupplierListItemViewModel
{
    public int Id { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Location { get; set; }
    public string? MaterialsSupplied { get; set; }
    public string Status { get; set; } = string.Empty;
    public int PurchaseCount { get; set; }
    public decimal TotalPurchasedValue { get; set; }
}

public class SupplierFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Supplier name is required.")]
    [StringLength(200)]
    [Display(Name = "Supplier Name")]
    public string SupplierName { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Contact Person")]
    public string? ContactPerson { get; set; }

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [StringLength(30)]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(200)]
    public string? Email { get; set; }

    [StringLength(200)]
    public string? Location { get; set; }

    [StringLength(500)]
    [Display(Name = "Materials Supplied")]
    public string? MaterialsSupplied { get; set; }

    [Required]
    [StringLength(30)]
    public string Status { get; set; } = "Active";
}

public class SupplierPurchaseHistoryItemViewModel
{
    public int PurchaseId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public DateTime PurchaseDate { get; set; }
}

public class SupplierDetailsViewModel
{
    public Supplier Supplier { get; set; } = null!;
    public int PurchaseCount { get; set; }
    public decimal TotalPurchasedValue { get; set; }
    public DateTime? LastPurchaseDate { get; set; }
    public List<SupplierPurchaseHistoryItemViewModel> PurchaseHistory { get; set; } = new();
}
