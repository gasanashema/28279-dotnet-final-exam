using System.ComponentModel.DataAnnotations;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class CategorySelectOption
{
    public int Id { get; set; }
    public string CategoryName { get; set; } = string.Empty;
}

public class MaterialCategoryListItemViewModel
{
    public int Id { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int MaterialsCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class MaterialCategoryIndexViewModel
{
    public string? Search { get; set; }
    public List<MaterialCategoryListItemViewModel> Categories { get; set; } = new();
}

public class MaterialCategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(150)]
    [Display(Name = "Category Name")]
    public string CategoryName { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }
}

public class MaterialCategoryDeleteViewModel
{
    public MaterialCategory Category { get; set; } = null!;
    public int LinkedMaterialsCount { get; set; }
    public bool HasLinkedMaterials => LinkedMaterialsCount > 0;
}

public class MaterialListItemViewModel
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal CurrentPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class MaterialsIndexViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? Status { get; set; }
    public List<CategorySelectOption> Categories { get; set; } = new();
    public List<MaterialListItemViewModel> Materials { get; set; } = new();
}

public class MaterialFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Material category is required.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Material name is required.")]
    [StringLength(200)]
    [Display(Name = "Material Name")]
    public string MaterialName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Unit of measure is required.")]
    [StringLength(50)]
    [Display(Name = "Unit of Measure")]
    public string Unit { get; set; } = string.Empty;

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Reference price must be greater than zero.")]
    [Display(Name = "Reference Price (RWF)")]
    public decimal CurrentPrice { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    [Required]
    [StringLength(30)]
    public string Status { get; set; } = "Active";

    public List<CategorySelectOption> Categories { get; set; } = new();
}

public class MaterialProjectStockRowViewModel
{
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public decimal QuantityAvailable { get; set; }
    public decimal MinimumQuantity { get; set; }
    public decimal AverageUnitPrice { get; set; }
}

public class MaterialDetailsViewModel
{
    public Material Material { get; set; } = null!;
    public string CategoryName { get; set; } = string.Empty;
    public int PurchasesCount { get; set; }
    public int UsagesCount { get; set; }
    public decimal TotalStockQuantity { get; set; }
    public List<MaterialProjectStockRowViewModel> ProjectStocks { get; set; } = new();
}

public class MaterialDeleteViewModel
{
    public Material Material { get; set; } = null!;
    public string CategoryName { get; set; } = string.Empty;
    public int PurchasesCount { get; set; }
    public int UsagesCount { get; set; }
    public bool HasActiveReferences => PurchasesCount > 0 || UsagesCount > 0;
}
