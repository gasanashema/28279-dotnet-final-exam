using System.ComponentModel.DataAnnotations;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class ProjectTaskListItemViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int? AssignedToUserId { get; set; }
    public string AssignedToName { get; set; } = "Unassigned";
    public string Title { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public int CompletionPercentage { get; set; }
    public bool IsOverdue { get; set; }
    public bool IsDueSoon { get; set; }
}

public class TasksIndexViewModel
{
    public int? ProjectId { get; set; }
    public string? StatusFilter { get; set; }
    public string? PriorityFilter { get; set; }
    public bool MyTasks { get; set; }
    public bool OverdueOnly { get; set; }
    public string? Search { get; set; }
    public bool CanManageTasks { get; set; }
    public int OpenCount { get; set; }
    public int DueSoonCount { get; set; }
    public int OverdueCount { get; set; }
    public int CompletedCount { get; set; }
    public List<SelectItemOption> Projects { get; set; } = new();
    public List<ProjectTaskListItemViewModel> Tasks { get; set; } = new();
}

public class TaskFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Project is required.")]
    [Display(Name = "Project")]
    public int ProjectId { get; set; }

    [Display(Name = "Assign To User")]
    public int? AssignedToUserId { get; set; }

    [Required(ErrorMessage = "Task title is required.")]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required]
    public string Priority { get; set; } = "Medium";

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Due Date")]
    public DateTime DueDate { get; set; } = DateTime.UtcNow.Date.AddDays(5);

    [Required]
    public string Status { get; set; } = "Pending";

    [Range(0, 100, ErrorMessage = "Completion percentage must be between 0 and 100.")]
    [Display(Name = "Completion (%)")]
    public int CompletionPercentage { get; set; }

    public List<SelectItemOption> Projects { get; set; } = new();
    public List<SelectItemOption> Assignees { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DueDate.Date < StartDate.Date)
        {
            yield return new ValidationResult(
                "Due date must be on or after the start date.",
                new[] { nameof(DueDate) });
        }
    }
}

public class TaskDetailsViewModel
{
    public ProjectTask Task { get; set; } = null!;
    public string ProjectName { get; set; } = string.Empty;
    public string AssignedToName { get; set; } = "Unassigned";
    public string CreatedByName { get; set; } = "System";
    public bool IsOverdue { get; set; }
    public bool IsDueSoon { get; set; }
    public bool CanManageTasks { get; set; }
}
