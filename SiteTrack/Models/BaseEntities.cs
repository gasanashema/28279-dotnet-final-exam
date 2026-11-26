using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SiteTrack.Models;

/// <summary>
/// Tracks creation and update timestamps in UTC.
/// </summary>
public interface IAuditableTimestamps
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Enables global EF Core query-filtered soft deletion hidden from the UI.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAt { get; set; }
    int? DeletedById { get; set; }
}

/// <summary>
/// Base class for mutable domain entities supporting audit timestamps and soft deletion.
/// </summary>
public abstract class BaseAuditableEntity : IAuditableTimestamps, ISoftDeletable
{
    [Column("created_at")]
    [Display(Name = "Created At")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    [Display(Name = "Updated At")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [Column("is_deleted")]
    public bool IsDeleted { get; set; } = false;

    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }

    [Column("deleted_by")]
    public int? DeletedById { get; set; }
}
