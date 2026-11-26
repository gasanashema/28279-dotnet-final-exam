using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SiteTrack.Models;

[Table("users")]
public class User : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(200)]
    [Column("full_name")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Username is required.")]
    [StringLength(100)]
    [Column("username")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(255)]
    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(255)]
    [Column("password")]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [Column("role")]
    public string Role { get; set; } = "SiteManager";

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [StringLength(30)]
    [Column("phone")]
    public string? Phone { get; set; }

    [Required]
    [StringLength(30)]
    [Column("status")]
    public string Status { get; set; } = "Active";

    public ICollection<Project> CreatedProjects { get; set; } = new List<Project>();
    public ICollection<ProjectManager> ProjectAssignments { get; set; } = new List<ProjectManager>();
    public ICollection<UserPermission> Permissions { get; set; } = new List<UserPermission>();
    public ICollection<OtpVerification> OtpVerifications { get; set; } = new List<OtpVerification>();
    public ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();
}

[Table("user_permissions")]
public class UserPermission : BaseAuditableEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("user_id")]
    public int UserId { get; set; }
    public User? User { get; set; }

    [Required]
    [StringLength(100)]
    [Column("permission_key")]
    [Display(Name = "Permission")]
    public string PermissionKey { get; set; } = string.Empty;

    [Column("is_granted")]
    [Display(Name = "Granted")]
    public bool IsGranted { get; set; } = true;
}

[Table("otp_verifications")]
public class OtpVerification
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("user_id")]
    public int UserId { get; set; }
    public User? User { get; set; }

    [Required]
    [StringLength(10)]
    [Column("otp_code")]
    [Display(Name = "OTP Code")]
    public string OtpCode { get; set; } = string.Empty;

    [Required]
    [Column("expires_at")]
    public DateTime ExpiresAt { get; set; }

    [Column("is_used")]
    public bool IsUsed { get; set; } = false;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("notification_logs")]
public class NotificationLog
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("user_id")]
    public int UserId { get; set; }
    public User? User { get; set; }

    [Required]
    [StringLength(100)]
    [Column("event_type")]
    [Display(Name = "Event Type")]
    public string EventType { get; set; } = string.Empty;

    [Required]
    [Column("message")]
    public string Message { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    [Column("channel")]
    public string Channel { get; set; } = "Email";

    [Required]
    [StringLength(30)]
    [Column("status")]
    public string Status { get; set; } = "Sent";

    [Column("is_read")]
    public bool IsRead { get; set; } = false;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

[Table("audit_logs")]
public class AuditLog
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("actor_user_id")]
    public int? ActorUserId { get; set; }
    public User? ActorUser { get; set; }

    [Required]
    [StringLength(80)]
    [Column("action")]
    public string Action { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Column("entity_name")]
    [Display(Name = "Entity")]
    public string EntityName { get; set; } = string.Empty;

    [Column("entity_id")]
    [Display(Name = "Record ID")]
    public int? EntityId { get; set; }

    [Required]
    [StringLength(500)]
    [Column("summary")]
    public string Summary { get; set; } = string.Empty;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
