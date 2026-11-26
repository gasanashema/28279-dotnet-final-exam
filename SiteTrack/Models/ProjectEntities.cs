using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SiteTrack.Models;

[Table("projects")]
public class Project : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Project name is required.")]
    [StringLength(200)]
    [Column("project_name")]
    [Display(Name = "Project Name")]
    public string ProjectName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Location is required.")]
    [StringLength(200)]
    [Column("location")]
    public string Location { get; set; } = string.Empty;

    [StringLength(2000)]
    [Column("description")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Start date is required.")]
    [DataType(DataType.Date)]
    [Column("start_date")]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "Expected end date is required.")]
    [DataType(DataType.Date)]
    [Column("expected_end_date")]
    [Display(Name = "Expected End Date")]
    public DateTime ExpectedEndDate { get; set; }

    [Required]
    [StringLength(30)]
    [Column("status")]
    public string Status { get; set; } = "Planning";

    [Range(0, 999999999999.99, ErrorMessage = "Budget must be non-negative.")]
    [Column("budget", TypeName = "decimal(15,2)")]
    [Display(Name = "Estimated Budget")]
    public decimal? Budget { get; set; }

    [Required]
    [Column("created_by")]
    public int CreatedById { get; set; }
    public User? CreatedBy { get; set; }

    public ICollection<ProjectManager> ProjectManagers { get; set; } = new List<ProjectManager>();
    public ICollection<ProjectMaterialStock> MaterialStocks { get; set; } = new List<ProjectMaterialStock>();
    public ICollection<MaterialPurchase> MaterialPurchases { get; set; } = new List<MaterialPurchase>();
    public ICollection<MaterialUsage> MaterialUsages { get; set; } = new List<MaterialUsage>();
    public ICollection<ProjectActivity> Activities { get; set; } = new List<ProjectActivity>();
    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
    public ICollection<DailySiteReport> DailySiteReports { get; set; } = new List<DailySiteReport>();
    public ICollection<WorkerAttendance> WorkerAttendances { get; set; } = new List<WorkerAttendance>();
    public ICollection<WorkerPayment> WorkerPayments { get; set; } = new List<WorkerPayment>();
}

[Table("project_managers")]
public class ProjectManager : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("project_id")]
    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    [Required]
    [Column("user_id")]
    public int UserId { get; set; }
    public User? User { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Column("assigned_date")]
    [Display(Name = "Assigned Date")]
    public DateTime AssignedDate { get; set; } = DateTime.UtcNow.Date;

    [Required]
    [StringLength(30)]
    [Column("status")]
    public string Status { get; set; } = "Active";
}

[Table("project_activities")]
public class ProjectActivity : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("project_id")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    [Required(ErrorMessage = "Activity title is required.")]
    [StringLength(200)]
    [Column("activity_title")]
    [Display(Name = "Activity Title")]
    public string ActivityTitle { get; set; } = string.Empty;

    [StringLength(2000)]
    [Column("activity_description")]
    [Display(Name = "Description")]
    public string? ActivityDescription { get; set; }

    [Required(ErrorMessage = "Activity date is required.")]
    [DataType(DataType.Date)]
    [Column("activity_date")]
    [Display(Name = "Activity Date")]
    public DateTime ActivityDate { get; set; } = DateTime.UtcNow.Date;

    [Required]
    [Range(0, 100, ErrorMessage = "Progress percentage must be an integer between 0 and 100.")]
    [Column("progress_percentage")]
    [Display(Name = "Progress (%)")]
    public int ProgressPercentage { get; set; }

    [Required]
    [Column("recorded_by")]
    public int RecordedById { get; set; }
    public User? RecordedBy { get; set; }
}

[Table("project_tasks")]
public class ProjectTask : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("project_id")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    [Column("assigned_to_user_id")]
    [Display(Name = "Assigned To")]
    public int? AssignedToUserId { get; set; }
    public User? AssignedToUser { get; set; }

    [Required(ErrorMessage = "Task title is required.")]
    [StringLength(200)]
    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    [Column("description")]
    public string? Description { get; set; }

    [Required]
    [StringLength(20)]
    [Column("priority")]
    public string Priority { get; set; } = "Medium";

    [Required]
    [DataType(DataType.Date)]
    [Column("start_date")]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;

    [Required]
    [DataType(DataType.Date)]
    [Column("due_date")]
    [Display(Name = "Due Date")]
    public DateTime DueDate { get; set; } = DateTime.UtcNow.Date.AddDays(7);

    [Required]
    [StringLength(30)]
    [Column("status")]
    public string Status { get; set; } = "Pending";

    [Range(0, 100, ErrorMessage = "Completion percentage must be between 0 and 100.")]
    [Column("completion_percentage")]
    [Display(Name = "Completion (%)")]
    public int CompletionPercentage { get; set; } = 0;

    [Required]
    [Column("created_by")]
    public int CreatedById { get; set; }
    public User? CreatedBy { get; set; }
}

[Table("daily_site_reports")]
public class DailySiteReport : BaseAuditableEntity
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
    [DataType(DataType.Date)]
    [Column("report_date")]
    [Display(Name = "Report Date")]
    public DateTime ReportDate { get; set; } = DateTime.UtcNow.Date;

    [Required(ErrorMessage = "Work completed summary is required.")]
    [StringLength(3000)]
    [Column("work_completed")]
    [Display(Name = "Work Completed")]
    public string WorkCompleted { get; set; } = string.Empty;

    [Range(0, 10000, ErrorMessage = "Workers present count must be non-negative.")]
    [Column("workers_present_count")]
    [Display(Name = "Workers Present")]
    public int WorkersPresentCount { get; set; }

    [StringLength(2000)]
    [Column("materials_consumed_summary")]
    [Display(Name = "Materials Consumed")]
    public string? MaterialsConsumedSummary { get; set; }

    [StringLength(2000)]
    [Column("challenges_encountered")]
    [Display(Name = "Challenges Encountered")]
    public string? ChallengesEncountered { get; set; }

    [StringLength(2000)]
    [Column("planned_next_day_work")]
    [Display(Name = "Planned Next Day Work")]
    public string? PlannedNextDayWork { get; set; }

    [Required]
    [Column("recorded_by")]
    public int RecordedById { get; set; }
    public User? RecordedBy { get; set; }

    public ICollection<DailySiteReportPhoto> Photos { get; set; } = new List<DailySiteReportPhoto>();
}

[Table("daily_site_report_photos")]
public class DailySiteReportPhoto : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("daily_site_report_id")]
    public int DailySiteReportId { get; set; }
    public DailySiteReport? DailySiteReport { get; set; }

    [Required]
    [StringLength(500)]
    [Column("file_path")]
    public string FilePath { get; set; } = string.Empty;

    [StringLength(250)]
    [Column("caption")]
    public string? Caption { get; set; }
}
