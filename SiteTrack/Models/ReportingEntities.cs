using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SiteTrack.Models;

[Table("scheduled_report_snapshots")]
public class ScheduledReportSnapshot : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [StringLength(80)]
    [Column("report_type")]
    [Display(Name = "Report Type")]
    public string ReportType { get; set; } = string.Empty;

    [Column("project_id")]
    public int? ProjectId { get; set; }
    public Project? Project { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Column("period_start")]
    public DateTime PeriodStart { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Column("period_end")]
    public DateTime PeriodEnd { get; set; }

    [Required]
    [StringLength(20)]
    [Column("format")]
    public string Format { get; set; } = "PDF";

    [StringLength(500)]
    [Column("file_path")]
    public string? FilePath { get; set; }

    [StringLength(1000)]
    [Column("summary_text")]
    public string? SummaryText { get; set; }

    [Column("generated_at")]
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}
