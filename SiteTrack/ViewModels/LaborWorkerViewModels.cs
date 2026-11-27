using System.ComponentModel.DataAnnotations;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class WorkerTypeOptionViewModel
{
    public int Id { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public decimal DefaultDailyRate { get; set; }
}

public class WorkerTypeListItemViewModel
{
    public int Id { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public decimal DefaultDailyRate { get; set; }
    public string? Description { get; set; }
    public int WorkersCount { get; set; }
}

public class WorkerTypesIndexViewModel
{
    public string? Search { get; set; }
    public List<WorkerTypeListItemViewModel> WorkerTypes { get; set; } = new();
}

public class WorkerTypeFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Worker type name is required.")]
    [StringLength(150)]
    [Display(Name = "Worker Type Name")]
    public string TypeName { get; set; } = string.Empty;

    [Required]
    [Range(0.01, 999999999.99, ErrorMessage = "Default daily rate must be greater than zero.")]
    [Display(Name = "Default Daily Rate (RWF)")]
    public decimal DefaultDailyRate { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }
}

public class WorkerTypeDeleteViewModel
{
    public WorkerType WorkerType { get; set; } = null!;
    public int LinkedWorkersCount { get; set; }
    public bool HasLinkedWorkers => LinkedWorkersCount > 0;
}

public class SiteWorkerListItemViewModel
{
    public int Id { get; set; }
    public int WorkerTypeId { get; set; }
    public string WorkerTypeName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public decimal DailyRate { get; set; }
    public string Status { get; set; } = string.Empty;
    public int AttendanceCount { get; set; }
}

public class SiteWorkersIndexViewModel
{
    public int? WorkerTypeId { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public List<WorkerTypeOptionViewModel> WorkerTypes { get; set; } = new();
    public List<SiteWorkerListItemViewModel> Workers { get; set; } = new();
}

public class SiteWorkerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Worker type is required.")]
    [Display(Name = "Worker Type")]
    public int WorkerTypeId { get; set; }

    [Required(ErrorMessage = "Worker full name is required.")]
    [StringLength(200)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [StringLength(30)]
    public string? Phone { get; set; }

    [Range(0.01, 999999999.99, ErrorMessage = "Daily rate must be greater than zero.")]
    [Display(Name = "Daily Rate (RWF)")]
    public decimal? DailyRate { get; set; }

    [Required]
    [StringLength(30)]
    public string Status { get; set; } = "Active";

    public List<WorkerTypeOptionViewModel> WorkerTypes { get; set; } = new();
}

public class SiteWorkerDetailsViewModel
{
    public SiteWorker Worker { get; set; } = null!;
    public string WorkerTypeName { get; set; } = string.Empty;
    public decimal TypeDefaultRate { get; set; }
    public int TotalAttendances { get; set; }
    public int PresentDays { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalPending { get; set; }
}
