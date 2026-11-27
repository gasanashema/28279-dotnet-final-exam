using System.ComponentModel.DataAnnotations;

namespace SiteTrack.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Username or email is required.")]
    [Display(Name = "Username or Email")]
    public string UsernameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class VerifyOtpViewModel
{
    [Required(ErrorMessage = "Please enter the 6-digit OTP code sent to your email.")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP code must be 6 digits.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "OTP code must contain 6 digits.")]
    [Display(Name = "6-Digit Verification Code")]
    public string OtpCode { get; set; } = string.Empty;

    public string? MaskedEmail { get; set; }
    public string? ReturnUrl { get; set; }
    public int? NotificationLogId { get; set; }
    public string DeliveryStatus { get; set; } = "Queued";
    public string? DeliveryError { get; set; }
}
