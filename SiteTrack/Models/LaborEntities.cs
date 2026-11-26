using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SiteTrack.Models;

[Table("worker_types")]
public class WorkerType : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Worker type name is required.")]
    [StringLength(150)]
    [Column("type_name")]
    [Display(Name = "Worker Type")]
    public string TypeName { get; set; } = string.Empty;

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Default daily rate must be greater than zero.")]
    [Column("default_daily_rate", TypeName = "decimal(15,2)")]
    [Display(Name = "Default Daily Rate")]
    public decimal DefaultDailyRate { get; set; }

    [StringLength(1000)]
    [Column("description")]
    public string? Description { get; set; }

    public ICollection<SiteWorker> Workers { get; set; } = new List<SiteWorker>();
}

[Table("site_workers")]
public class SiteWorker : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("worker_type_id")]
    [Display(Name = "Worker Type")]
    public int WorkerTypeId { get; set; }
    public WorkerType? WorkerType { get; set; }

    [Required(ErrorMessage = "Worker full name is required.")]
    [StringLength(200)]
    [Column("full_name")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [StringLength(30)]
    [Column("phone")]
    public string? Phone { get; set; }

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Daily rate must be greater than zero.")]
    [Column("daily_rate", TypeName = "decimal(15,2)")]
    [Display(Name = "Daily Rate")]
    public decimal DailyRate { get; set; }

    [Required]
    [StringLength(30)]
    [Column("status")]
    public string Status { get; set; } = "Active";

    public ICollection<WorkerAttendance> Attendances { get; set; } = new List<WorkerAttendance>();
    public ICollection<WorkerPayment> Payments { get; set; } = new List<WorkerPayment>();
}

[Table("worker_attendance")]
public class WorkerAttendance : BaseAuditableEntity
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
    [Column("worker_id")]
    [Display(Name = "Worker")]
    public int WorkerId { get; set; }
    public SiteWorker? Worker { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Column("work_date")]
    [Display(Name = "Work Date")]
    public DateTime WorkDate { get; set; } = DateTime.UtcNow.Date;

    [Required]
    [StringLength(30)]
    [Column("attendance_status")]
    [Display(Name = "Status")]
    public string AttendanceStatus { get; set; } = "Present";

    [StringLength(1000)]
    [Column("work_description")]
    [Display(Name = "Work Description")]
    public string? WorkDescription { get; set; }

    [Required]
    [Column("recorded_by")]
    public int RecordedById { get; set; }
    public User? RecordedBy { get; set; }

    public WorkerPayment? Payment { get; set; }
}

[Table("worker_payments")]
public class WorkerPayment : BaseAuditableEntity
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
    [Column("worker_id")]
    [Display(Name = "Worker")]
    public int WorkerId { get; set; }
    public SiteWorker? Worker { get; set; }

    [Required]
    [Column("attendance_id")]
    [Display(Name = "Attendance Record")]
    public int AttendanceId { get; set; }
    public WorkerAttendance? Attendance { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Column("work_date")]
    [Display(Name = "Work Date")]
    public DateTime WorkDate { get; set; }

    [Required]
    [Range(0.01, 999999999.99)]
    [Column("daily_rate", TypeName = "decimal(15,2)")]
    [Display(Name = "Daily Rate")]
    public decimal DailyRate { get; set; }

    [Required]
    [Range(0, 999999999.99)]
    [Column("amount_owed", TypeName = "decimal(15,2)")]
    [Display(Name = "Amount Owed")]
    public decimal AmountOwed { get; set; }

    [Range(0, 999999999.99)]
    [Column("amount_paid", TypeName = "decimal(15,2)")]
    [Display(Name = "Amount Paid")]
    public decimal AmountPaid { get; set; }

    [Required]
    [StringLength(30)]
    [Column("payment_status")]
    [Display(Name = "Payment Status")]
    public string PaymentStatus { get; set; } = "Pending";

    [Column("paid_by")]
    public int? PaidById { get; set; }
    public User? PaidBy { get; set; }

    [StringLength(1000)]
    [Column("notes")]
    public string? Notes { get; set; }
}
