using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class ProjectActivityListItemViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string ActivityTitle { get; set; } = string.Empty;
    public string? ActivityDescription { get; set; }
    public DateTime ActivityDate { get; set; }
    public int ProgressPercentage { get; set; }
    public string RecordedByName { get; set; } = string.Empty;
}

public class ProjectActivitiesIndexViewModel
{
    public int? ProjectId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Search { get; set; }
    public List<SelectItemOption> Projects { get; set; } = new();
    public List<ProjectActivityListItemViewModel> Activities { get; set; } = new();
}

public class ProjectActivityFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Project is required.")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "Activity title is required.")]
    [StringLength(200)]
    [Display(Name = "Activity Title")]
    public string ActivityTitle { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Description")]
    public string? ActivityDescription { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Activity Date")]
    public DateTime ActivityDate { get; set; } = DateTime.UtcNow.Date;

    [Required]
    [Range(0, 100, ErrorMessage = "Progress percentage must be between 0 and 100.")]
    [Display(Name = "Progress (%)")]
    public int ProgressPercentage { get; set; }

    public List<SelectItemOption> Projects { get; set; } = new();
}

public class ProjectActivityDetailsViewModel
{
    public ProjectActivity Activity { get; set; } = null!;
    public string ProjectName { get; set; } = string.Empty;
    public string RecordedByName { get; set; } = string.Empty;
}

public class DailySiteReportListItemViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public DateTime ReportDate { get; set; }
    public string WorkCompleted { get; set; } = string.Empty;
    public int WorkersPresentCount { get; set; }
    public int PhotosCount { get; set; }
    public string RecordedByName { get; set; } = string.Empty;
}

public class DailySiteReportsIndexViewModel
{
    public int? ProjectId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Search { get; set; }
    public List<SelectItemOption> Projects { get; set; } = new();
    public List<DailySiteReportListItemViewModel> Reports { get; set; } = new();
}

public class DailySiteReportPhotoItemViewModel
{
    public int Id { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string? Caption { get; set; }
}

public class DailySiteReportFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Project is required.")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Report Date")]
    public DateTime ReportDate { get; set; } = DateTime.UtcNow.Date;

    [Required(ErrorMessage = "Work completed summary is required.")]
    [StringLength(3000)]
    [Display(Name = "Work Completed Today")]
    public string WorkCompleted { get; set; } = string.Empty;

    [Range(0, 10000, ErrorMessage = "Workers present count must be non-negative.")]
    [Display(Name = "Workers Present Count")]
    public int WorkersPresentCount { get; set; }

    [StringLength(2000)]
    [Display(Name = "Materials Consumed Summary")]
    public string? MaterialsConsumedSummary { get; set; }

    [StringLength(2000)]
    [Display(Name = "Challenges Encountered")]
    public string? ChallengesEncountered { get; set; }

    [StringLength(2000)]
    [Display(Name = "Planned Next-Day Work")]
    public string? PlannedNextDayWork { get; set; }

    [Display(Name = "Construction Progress Photos (JPG, PNG, WEBP up to 5 MB each)")]
    public List<IFormFile>? Photos { get; set; }

    [StringLength(250)]
    [Display(Name = "Photo Caption (Optional)")]
    public string? PhotoCaption { get; set; }

    public List<SelectItemOption> Projects { get; set; } = new();
    public List<DailySiteReportPhotoItemViewModel> ExistingPhotos { get; set; } = new();
}

public class DailySiteReportDetailsViewModel
{
    public DailySiteReport Report { get; set; } = null!;
    public string ProjectName { get; set; } = string.Empty;
    public string RecordedByName { get; set; } = string.Empty;
    public List<DailySiteReportPhotoItemViewModel> Photos { get; set; } = new();
}
