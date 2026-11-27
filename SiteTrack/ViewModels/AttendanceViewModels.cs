using System.ComponentModel.DataAnnotations;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class WorkerAttendanceListItemViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int WorkerId { get; set; }
    public string WorkerName { get; set; } = string.Empty;
    public string WorkerTypeName { get; set; } = string.Empty;
    public DateTime WorkDate { get; set; }
    public string AttendanceStatus { get; set; } = string.Empty;
    public string? WorkDescription { get; set; }
    public bool HasPayment { get; set; }
}

public class WorkerAttendanceIndexViewModel
{
    public int? ProjectId { get; set; }
    public int? WorkerId { get; set; }
    public DateTime? WorkDate { get; set; }
    public string? StatusFilter { get; set; }
    public int PresentCount { get; set; }
    public int HalfDayCount { get; set; }
    public int AbsentCount { get; set; }
    public List<SelectItemOption> Projects { get; set; } = new();
    public List<SelectItemOption> Workers { get; set; } = new();
    public List<WorkerAttendanceListItemViewModel> Attendances { get; set; } = new();
}

public class WorkerAttendanceFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Project is required.")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Site worker is required.")]
    [Display(Name = "Site Worker")]
    public int WorkerId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Work Date")]
    public DateTime WorkDate { get; set; } = DateTime.UtcNow.Date;

    [Required]
    [StringLength(30)]
    [Display(Name = "Attendance Status")]
    public string AttendanceStatus { get; set; } = "Present";

    [StringLength(1000)]
    [Display(Name = "Work Description")]
    public string? WorkDescription { get; set; }

    public List<SelectItemOption> Projects { get; set; } = new();
    public List<SelectItemOption> ActiveWorkers { get; set; } = new();
}

public class BulkAttendanceRowViewModel
{
    public int WorkerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string WorkerTypeName { get; set; } = string.Empty;
    public decimal DailyRate { get; set; }
    public bool AlreadyMarked { get; set; }
    public string? ExistingStatus { get; set; }
    public bool Selected { get; set; }
    public string AttendanceStatus { get; set; } = "Present";
    public string? WorkDescription { get; set; }
}

public class BulkAttendanceSheetViewModel
{
    [Required(ErrorMessage = "Project is required.")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Work Date")]
    public DateTime WorkDate { get; set; } = DateTime.UtcNow.Date;

    public List<SelectItemOption> Projects { get; set; } = new();
    public List<BulkAttendanceRowViewModel> Rows { get; set; } = new();
}

public class WorkerAttendanceDeleteViewModel
{
    public WorkerAttendance Attendance { get; set; } = null!;
    public string ProjectName { get; set; } = string.Empty;
    public string WorkerName { get; set; } = string.Empty;
    public bool HasLinkedPayment { get; set; }
}
