using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SiteTrack.Models;

[Table("material_categories")]
public class MaterialCategory : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(150)]
    [Column("category_name")]
    [Display(Name = "Category Name")]
    public string CategoryName { get; set; } = string.Empty;

    [StringLength(1000)]
    [Column("description")]
    public string? Description { get; set; }

    public ICollection<Material> Materials { get; set; } = new List<Material>();
}

[Table("materials")]
public class Material : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Material category is required.")]
    [Column("category_id")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }
    public MaterialCategory? Category { get; set; }

    [Required(ErrorMessage = "Material name is required.")]
    [StringLength(200)]
    [Column("material_name")]
    [Display(Name = "Material Name")]
    public string MaterialName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Unit of measure is required.")]
    [StringLength(50)]
    [Column("unit")]
    public string Unit { get; set; } = string.Empty;

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Current reference price must be greater than zero.")]
    [Column("current_price", TypeName = "decimal(15,2)")]
    [Display(Name = "Reference Price")]
    public decimal CurrentPrice { get; set; }

    [StringLength(1000)]
    [Column("description")]
    public string? Description { get; set; }

    [Required]
    [StringLength(30)]
    [Column("status")]
    public string Status { get; set; } = "Active";
}

[Table("suppliers")]
public class Supplier : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Supplier name is required.")]
    [StringLength(200)]
    [Column("supplier_name")]
    [Display(Name = "Supplier Name")]
    public string SupplierName { get; set; } = string.Empty;

    [StringLength(150)]
    [Column("contact_person")]
    [Display(Name = "Contact Person")]
    public string? ContactPerson { get; set; }

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [StringLength(30)]
    [Column("phone")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(200)]
    [Column("email")]
    public string? Email { get; set; }

    [StringLength(200)]
    [Column("location")]
    public string? Location { get; set; }

    [StringLength(500)]
    [Column("materials_supplied")]
    [Display(Name = "Materials Supplied")]
    public string? MaterialsSupplied { get; set; }

    [Required]
    [StringLength(30)]
    [Column("status")]
    public string Status { get; set; } = "Active";

    public ICollection<MaterialPurchase> Purchases { get; set; } = new List<MaterialPurchase>();
}

[Table("material_purchases")]
public class MaterialPurchase : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("project_id")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    [Required]
    [Column("material_id")]
    [Display(Name = "Material")]
    public int MaterialId { get; set; }
    public Material? Material { get; set; }

    [Column("supplier_id")]
    [Display(Name = "Supplier")]
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    [Required(ErrorMessage = "Supplier name is required.")]
    [StringLength(200)]
    [Column("supplier_name")]
    [Display(Name = "Supplier Name")]
    public string SupplierName { get; set; } = string.Empty;

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Quantity must be greater than zero.")]
    [Column("quantity", TypeName = "decimal(15,2)")]
    public decimal Quantity { get; set; }

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Unit price must be greater than zero.")]
    [Column("unit_price", TypeName = "decimal(15,2)")]
    [Display(Name = "Unit Price")]
    public decimal UnitPrice { get; set; }

    [Column("total_price", TypeName = "decimal(15,2)")]
    [Display(Name = "Total Price")]
    public decimal TotalPrice { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Column("purchase_date")]
    [Display(Name = "Purchase Date")]
    public DateTime PurchaseDate { get; set; } = DateTime.UtcNow.Date;

    [Required]
    [Column("recorded_by")]
    public int RecordedById { get; set; }
    public User? RecordedBy { get; set; }
}

[Table("project_material_stock")]
public class ProjectMaterialStock : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("project_id")]
    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    [Required]
    [Column("material_id")]
    public int MaterialId { get; set; }
    public Material? Material { get; set; }

    [Range(0, 999999999.99, ErrorMessage = "Available quantity cannot be negative.")]
    [Column("quantity_available", TypeName = "decimal(15,2)")]
    [Display(Name = "Quantity Available")]
    public decimal QuantityAvailable { get; set; }

    [Range(0, 999999999.99, ErrorMessage = "Minimum quantity cannot be negative.")]
    [Column("minimum_quantity", TypeName = "decimal(15,2)")]
    [Display(Name = "Minimum Quantity")]
    public decimal MinimumQuantity { get; set; } = 10m;

    [Range(0, 999999999.99)]
    [Column("average_unit_price", TypeName = "decimal(15,2)")]
    [Display(Name = "Average Unit Price")]
    public decimal AverageUnitPrice { get; set; }
}

[Table("material_stock_movements")]
public class MaterialStockMovement : IAuditableTimestamps
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("project_id")]
    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    [Required]
    [Column("material_id")]
    public int MaterialId { get; set; }
    public Material? Material { get; set; }

    [Required]
    [StringLength(30)]
    [Column("movement_type")]
    [Display(Name = "Movement Type")]
    public string MovementType { get; set; } = string.Empty;

    [Required]
    [Column("quantity", TypeName = "decimal(15,2)")]
    public decimal Quantity { get; set; }

    [Column("unit_price", TypeName = "decimal(15,2)")]
    [Display(Name = "Unit Price")]
    public decimal UnitPrice { get; set; }

    [Column("total_price", TypeName = "decimal(15,2)")]
    [Display(Name = "Total Price")]
    public decimal TotalPrice { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Column("movement_date")]
    [Display(Name = "Movement Date")]
    public DateTime MovementDate { get; set; } = DateTime.UtcNow.Date;

    [StringLength(500)]
    [Column("description")]
    public string? Description { get; set; }

    [StringLength(50)]
    [Column("reference_type")]
    public string? ReferenceType { get; set; }

    [Column("reference_id")]
    public int? ReferenceId { get; set; }

    [Required]
    [Column("recorded_by")]
    public int RecordedById { get; set; }
    public User? RecordedBy { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

[Table("material_usage")]
public class MaterialUsage : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("project_id")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    [Required]
    [Column("material_id")]
    [Display(Name = "Material")]
    public int MaterialId { get; set; }
    public Material? Material { get; set; }

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Quantity used must be greater than zero.")]
    [Column("quantity_used", TypeName = "decimal(15,2)")]
    [Display(Name = "Quantity Used")]
    public decimal QuantityUsed { get; set; }

    [Column("unit_price", TypeName = "decimal(15,2)")]
    [Display(Name = "Unit Price")]
    public decimal UnitPrice { get; set; }

    [Column("total_cost", TypeName = "decimal(15,2)")]
    [Display(Name = "Total Cost")]
    public decimal TotalCost { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Column("usage_date")]
    [Display(Name = "Usage Date")]
    public DateTime UsageDate { get; set; } = DateTime.UtcNow.Date;

    [Required(ErrorMessage = "Activity description is required.")]
    [StringLength(1000)]
    [Column("activity_description")]
    [Display(Name = "Activity Description")]
    public string ActivityDescription { get; set; } = string.Empty;

    [Required]
    [Column("recorded_by")]
    public int RecordedById { get; set; }
    public User? RecordedBy { get; set; }
}

[Table("material_wastages")]
public class MaterialWastage : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("project_id")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    [Required]
    [Column("material_id")]
    [Display(Name = "Material")]
    public int MaterialId { get; set; }
    public Material? Material { get; set; }

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Wasted quantity must be greater than zero.")]
    [Column("quantity_wasted", TypeName = "decimal(15,2)")]
    [Display(Name = "Quantity Wasted")]
    public decimal QuantityWasted { get; set; }

    [Required(ErrorMessage = "Reason for wastage is required.")]
    [StringLength(1000)]
    [Column("reason")]
    public string Reason { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Column("wastage_date")]
    [Display(Name = "Date")]
    public DateTime WastageDate { get; set; } = DateTime.UtcNow.Date;

    [StringLength(500)]
    [Column("evidence_file_path")]
    [Display(Name = "Supporting Evidence")]
    public string? EvidenceFilePath { get; set; }

    [Required]
    [Column("recorded_by")]
    public int RecordedById { get; set; }
    public User? RecordedBy { get; set; }
}

[Table("material_transfers")]
public class MaterialTransfer : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("source_project_id")]
    [Display(Name = "Source Project")]
    public int SourceProjectId { get; set; }
    public Project? SourceProject { get; set; }

    [Required]
    [Column("destination_project_id")]
    [Display(Name = "Destination Project")]
    public int DestinationProjectId { get; set; }
    public Project? DestinationProject { get; set; }

    [Required]
    [Column("material_id")]
    [Display(Name = "Material")]
    public int MaterialId { get; set; }
    public Material? Material { get; set; }

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Transfer quantity must be greater than zero.")]
    [Column("quantity", TypeName = "decimal(15,2)")]
    public decimal Quantity { get; set; }

    [Column("unit_price_snapshot", TypeName = "decimal(15,2)")]
    [Display(Name = "Unit Price")]
    public decimal UnitPriceSnapshot { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Column("transfer_date")]
    [Display(Name = "Transfer Date")]
    public DateTime TransferDate { get; set; } = DateTime.UtcNow.Date;

    [StringLength(1000)]
    [Column("notes")]
    public string? Notes { get; set; }

    [Required]
    [Column("recorded_by")]
    public int RecordedById { get; set; }
    public User? RecordedBy { get; set; }
}
