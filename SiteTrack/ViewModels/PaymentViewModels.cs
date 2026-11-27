using System.ComponentModel.DataAnnotations;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class EligibleAttendanceOptionViewModel
{
    public int AttendanceId { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int WorkerId { get; set; }
    public string WorkerName { get; set; } = string.Empty;
    public DateTime WorkDate { get; set; }
    public decimal DailyRate { get; set; }
    public string Label => $"{WorkDate:yyyy-MM-dd} — {WorkerName} ({ProjectName}) @ {DailyRate:N0} RWF";
}

public class WorkerPaymentListItemViewModel
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int WorkerId { get; set; }
    public string WorkerName { get; set; } = string.Empty;
    public int AttendanceId { get; set; }
    public DateTime WorkDate { get; set; }
    public decimal DailyRate { get; set; }
    public decimal AmountOwed { get; set; }
    public decimal AmountPaid { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string? PaidByName { get; set; }
}

public class WorkerPaymentsIndexViewModel
{
    public int? ProjectId { get; set; }
    public int? WorkerId { get; set; }
    public string? PaymentStatus { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public decimal TotalOwed { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalPending { get; set; }
    public List<SelectItemOption> Projects { get; set; } = new();
    public List<SelectItemOption> Workers { get; set; } = new();
    public List<WorkerPaymentListItemViewModel> Payments { get; set; } = new();
}

public class WorkerPaymentCreateViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Select a PRESENT attendance record.")]
    [Display(Name = "PRESENT Attendance Record")]
    public int AttendanceId { get; set; }

    [Display(Name = "Daily Rate (RWF)")]
    public decimal DailyRate { get; set; }

    [Display(Name = "Amount Owed (RWF)")]
    public decimal AmountOwed { get; set; }

    [Range(0, 999999999.99, ErrorMessage = "Amount paid cannot be negative.")]
    [Display(Name = "Amount Paid (RWF)")]
    public decimal? AmountPaid { get; set; }

    [Required]
    [Display(Name = "Payment Status")]
    public string PaymentStatus { get; set; } = "Paid";

    [StringLength(1000)]
    public string? Notes { get; set; }

    public List<EligibleAttendanceOptionViewModel> EligibleAttendances { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AmountPaid.HasValue && AmountOwed > 0m && AmountPaid.Value > AmountOwed)
        {
            yield return new ValidationResult(
                "Amount paid cannot exceed the amount owed.",
                new[] { nameof(AmountPaid) });
        }
    }
}

public class WorkerPaymentEditViewModel : IValidatableObject
{
    public int Id { get; set; }
    public int AttendanceId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string WorkerName { get; set; } = string.Empty;
    public DateTime WorkDate { get; set; }
    public decimal DailyRate { get; set; }
    public decimal AmountOwed { get; set; }

    [Required]
    [Range(0, 999999999.99, ErrorMessage = "Amount paid cannot be negative.")]
    [Display(Name = "Amount Paid (RWF)")]
    public decimal AmountPaid { get; set; }

    [Required]
    [Display(Name = "Payment Status")]
    public string PaymentStatus { get; set; } = "Pending";

    [StringLength(1000)]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AmountPaid > AmountOwed)
        {
            yield return new ValidationResult(
                "Amount paid cannot exceed the amount owed.",
                new[] { nameof(AmountPaid) });
        }
    }
}

public class WorkerPaymentDetailsViewModel
{
    public WorkerPayment Payment { get; set; } = null!;
    public string ProjectName { get; set; } = string.Empty;
    public string WorkerName { get; set; } = string.Empty;
    public string WorkerTypeName { get; set; } = string.Empty;
    public string AttendanceStatus { get; set; } = string.Empty;
    public string? PaidByName { get; set; }
}
