using System.ComponentModel.DataAnnotations;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class ProjectIndexViewModel
{
    public string? Search { get; set; }
    public string? StatusFilter { get; set; }
    public bool CanManageProjects { get; set; }
    public List<ProjectListItemViewModel> Projects { get; set; } = new();
}

public class ProjectListItemViewModel
{
    public int Id { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime ExpectedEndDate { get; set; }
    public decimal? Budget { get; set; }
    public int ActiveManagersCount { get; set; }
    public decimal MaterialSpend { get; set; }
    public decimal LaborSpend { get; set; }
    public int OpenTasksCount { get; set; }
}

public class ProjectFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Project name is required.")]
    [StringLength(200)]
    [Display(Name = "Project Name")]
    public string ProjectName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Location is required.")]
    [StringLength(200)]
    public string Location { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Start date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;

    [Required(ErrorMessage = "Expected end date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Expected End Date")]
    public DateTime ExpectedEndDate { get; set; } = DateTime.UtcNow.Date.AddMonths(6);

    [Required]
    [StringLength(30)]
    public string Status { get; set; } = "Planning";

    [Range(0, 999999999999.99, ErrorMessage = "Budget must be non-negative.")]
    [Display(Name = "Estimated Budget (RWF)")]
    public decimal? Budget { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ExpectedEndDate.Date < StartDate.Date)
        {
            yield return new ValidationResult(
                "Expected end date must be on or after the start date.",
                new[] { nameof(ExpectedEndDate) });
        }
    }
}

public class ProjectDetailsViewModel
{
    public Project Project { get; set; } = null!;
    public bool CanManageProjects { get; set; }
    public decimal MaterialSpend { get; set; }
    public decimal LaborSpend { get; set; }
    public decimal ActiveStockValue { get; set; }
    public List<AssignedManagerItemViewModel> AssignedManagers { get; set; } = new();
    public List<AvailableManagerOptionViewModel> AvailableSiteManagers { get; set; } = new();
    public List<ProjectActivitySummaryViewModel> RecentActivities { get; set; } = new();
    public List<ProjectTaskSummaryViewModel> RecentTasks { get; set; } = new();
}

public class AssignedManagerItemViewModel
{
    public int AssignmentId { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime AssignedDate { get; set; }
    public string Status { get; set; } = "Active";
}

public class AvailableManagerOptionViewModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
}

public class ProjectActivitySummaryViewModel
{
    public string Title { get; set; } = string.Empty;
    public DateTime ActivityDate { get; set; }
    public int ProgressPercentage { get; set; }
}

public class ProjectTaskSummaryViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public int CompletionPercentage { get; set; }
}

public class ProjectDeleteViewModel
{
    public Project Project { get; set; } = null!;
    public int StockMovementsCount { get; set; }
    public int PendingPaymentsCount { get; set; }
    public bool HasBlockingDependencies => StockMovementsCount > 0 || PendingPaymentsCount > 0;
}
