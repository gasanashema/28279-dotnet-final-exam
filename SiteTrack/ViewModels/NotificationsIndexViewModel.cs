using System.ComponentModel.DataAnnotations;
using SiteTrack.Models;

namespace SiteTrack.ViewModels;

public class NotificationsIndexViewModel
{
    public string? EventType { get; set; }
    public string? Status { get; set; }
    public int UnreadCount { get; set; }
    public List<NotificationLog> Notifications { get; set; } = new();

    [Required(ErrorMessage = "Recipient user is required.")]
    [Display(Name = "Recipient User")]
    public int TestUserId { get; set; }

    [Required]
    [Display(Name = "Channel")]
    public string TestChannel { get; set; } = "System";

    [EmailAddress(ErrorMessage = "Enter a valid override email address.")]
    [Display(Name = "Override Email (optional)")]
    public string? TestRecipientEmail { get; set; }

    [Required(ErrorMessage = "Message is required.")]
    [StringLength(500)]
    [Display(Name = "Message")]
    public string TestMessage { get; set; } = "SiteTrack SMTP & notification pipeline check.";

    public List<User> AvailableUsers { get; set; } = new();
}
