using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Models;

namespace SiteTrack.Data;

/// <summary>
/// Entity Framework Core database context for SiteTrack Construction Manager.
/// Applies relational mappings, unique constraints, global soft-delete filters, and UTC timestamps.
/// </summary>
public class SiteTrackDbContext : DbContext
{
    public SiteTrackDbContext(DbContextOptions<SiteTrackDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    public DbSet<OtpVerification> OtpVerifications => Set<OtpVerification>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectManager> ProjectManagers => Set<ProjectManager>();
    public DbSet<ProjectActivity> ProjectActivities => Set<ProjectActivity>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<DailySiteReport> DailySiteReports => Set<DailySiteReport>();
    public DbSet<DailySiteReportPhoto> DailySiteReportPhotos => Set<DailySiteReportPhoto>();

    public DbSet<MaterialCategory> MaterialCategories => Set<MaterialCategory>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<MaterialPurchase> MaterialPurchases => Set<MaterialPurchase>();
    public DbSet<ProjectMaterialStock> ProjectMaterialStocks => Set<ProjectMaterialStock>();
    public DbSet<MaterialStockMovement> MaterialStockMovements => Set<MaterialStockMovement>();
    public DbSet<MaterialUsage> MaterialUsages => Set<MaterialUsage>();
    public DbSet<MaterialWastage> MaterialWastages => Set<MaterialWastage>();
    public DbSet<MaterialTransfer> MaterialTransfers => Set<MaterialTransfer>();

    public DbSet<WorkerType> WorkerTypes => Set<WorkerType>();
    public DbSet<SiteWorker> SiteWorkers => Set<SiteWorker>();
    public DbSet<WorkerAttendance> WorkerAttendances => Set<WorkerAttendance>();
    public DbSet<WorkerPayment> WorkerPayments => Set<WorkerPayment>();

    public DbSet<ScheduledReportSnapshot> ScheduledReportSnapshots => Set<ScheduledReportSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply global soft-delete filter (!IsDeleted) across all ISoftDeletable entities.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var isDeletedProp = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
                var filter = Expression.Lambda(Expression.Equal(isDeletedProp, Expression.Constant(false)), parameter);
                entityType.SetQueryFilter(filter);
            }
        }

        // User & Security constraints
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Username).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<UserPermission>(entity =>
        {
            entity.HasIndex(up => new { up.UserId, up.PermissionKey }).IsUnique();
            entity.HasOne(up => up.User)
                .WithMany(u => u.Permissions)
                .HasForeignKey(up => up.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OtpVerification>()
            .HasOne(o => o.User)
            .WithMany(u => u.OtpVerifications)
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<NotificationLog>()
            .HasOne(n => n.User)
            .WithMany(u => u.NotificationLogs)
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<AuditLog>()
            .HasOne(a => a.ActorUser)
            .WithMany()
            .HasForeignKey(a => a.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Project & Site Operations
        modelBuilder.Entity<Project>()
            .HasOne(p => p.CreatedBy)
            .WithMany(u => u.CreatedProjects)
            .HasForeignKey(p => p.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ProjectManager>(entity =>
        {
            entity.HasIndex(pm => new { pm.ProjectId, pm.UserId }).IsUnique();
            entity.HasOne(pm => pm.Project)
                .WithMany(p => p.ProjectManagers)
                .HasForeignKey(pm => pm.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(pm => pm.User)
                .WithMany(u => u.ProjectAssignments)
                .HasForeignKey(pm => pm.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProjectActivity>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint("CK_project_activities_progress", "progress_percentage >= 0 AND progress_percentage <= 100"));
            entity.HasOne(a => a.Project)
                .WithMany(p => p.Activities)
                .HasForeignKey(a => a.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.RecordedBy)
                .WithMany()
                .HasForeignKey(a => a.RecordedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProjectTask>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint("CK_project_tasks_completion", "completion_percentage >= 0 AND completion_percentage <= 100"));
            entity.HasOne(t => t.Project)
                .WithMany(p => p.Tasks)
                .HasForeignKey(t => t.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(t => t.AssignedToUser)
                .WithMany()
                .HasForeignKey(t => t.AssignedToUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(t => t.CreatedBy)
                .WithMany()
                .HasForeignKey(t => t.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DailySiteReport>(entity =>
        {
            entity.HasOne(r => r.Project)
                .WithMany(p => p.DailySiteReports)
                .HasForeignKey(r => r.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.RecordedBy)
                .WithMany()
                .HasForeignKey(r => r.RecordedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DailySiteReportPhoto>()
            .HasOne(ph => ph.DailySiteReport)
            .WithMany(r => r.Photos)
            .HasForeignKey(ph => ph.DailySiteReportId)
            .OnDelete(DeleteBehavior.Restrict);

        // Materials, Stock & Supply Chain
        modelBuilder.Entity<Material>()
            .HasOne(m => m.Category)
            .WithMany(c => c.Materials)
            .HasForeignKey(m => m.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MaterialPurchase>(entity =>
        {
            entity.HasOne(mp => mp.Project)
                .WithMany(p => p.MaterialPurchases)
                .HasForeignKey(mp => mp.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(mp => mp.Material)
                .WithMany()
                .HasForeignKey(mp => mp.MaterialId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(mp => mp.Supplier)
                .WithMany(s => s.Purchases)
                .HasForeignKey(mp => mp.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(mp => mp.RecordedBy)
                .WithMany()
                .HasForeignKey(mp => mp.RecordedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProjectMaterialStock>(entity =>
        {
            entity.HasIndex(s => new { s.ProjectId, s.MaterialId }).IsUnique();
            entity.HasOne(s => s.Project)
                .WithMany(p => p.MaterialStocks)
                .HasForeignKey(s => s.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(s => s.Material)
                .WithMany()
                .HasForeignKey(s => s.MaterialId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MaterialStockMovement>(entity =>
        {
            entity.HasOne(m => m.Project)
                .WithMany()
                .HasForeignKey(m => m.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(m => m.Material)
                .WithMany()
                .HasForeignKey(m => m.MaterialId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(m => m.RecordedBy)
                .WithMany()
                .HasForeignKey(m => m.RecordedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MaterialUsage>(entity =>
        {
            entity.HasOne(u => u.Project)
                .WithMany(p => p.MaterialUsages)
                .HasForeignKey(u => u.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(u => u.Material)
                .WithMany()
                .HasForeignKey(u => u.MaterialId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(u => u.RecordedBy)
                .WithMany()
                .HasForeignKey(u => u.RecordedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MaterialWastage>(entity =>
        {
            entity.HasOne(w => w.Project)
                .WithMany()
                .HasForeignKey(w => w.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(w => w.Material)
                .WithMany()
                .HasForeignKey(w => w.MaterialId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(w => w.RecordedBy)
                .WithMany()
                .HasForeignKey(w => w.RecordedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MaterialTransfer>(entity =>
        {
            entity.HasOne(t => t.SourceProject)
                .WithMany()
                .HasForeignKey(t => t.SourceProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(t => t.DestinationProject)
                .WithMany()
                .HasForeignKey(t => t.DestinationProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(t => t.Material)
                .WithMany()
                .HasForeignKey(t => t.MaterialId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(t => t.RecordedBy)
                .WithMany()
                .HasForeignKey(t => t.RecordedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Labor, Attendance & Payments
        modelBuilder.Entity<SiteWorker>()
            .HasOne(w => w.WorkerType)
            .WithMany(wt => wt.Workers)
            .HasForeignKey(w => w.WorkerTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<WorkerAttendance>(entity =>
        {
            entity.HasIndex(a => new { a.ProjectId, a.WorkerId, a.WorkDate }).IsUnique();
            entity.HasOne(a => a.Project)
                .WithMany(p => p.WorkerAttendances)
                .HasForeignKey(a => a.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.Worker)
                .WithMany(w => w.Attendances)
                .HasForeignKey(a => a.WorkerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.RecordedBy)
                .WithMany()
                .HasForeignKey(a => a.RecordedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkerPayment>(entity =>
        {
            entity.HasIndex(p => p.AttendanceId).IsUnique();
            entity.HasOne(p => p.Project)
                .WithMany(pr => pr.WorkerPayments)
                .HasForeignKey(p => p.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Worker)
                .WithMany(w => w.Payments)
                .HasForeignKey(p => p.WorkerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Attendance)
                .WithOne(a => a.Payment)
                .HasForeignKey<WorkerPayment>(p => p.AttendanceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.PaidBy)
                .WithMany()
                .HasForeignKey(p => p.PaidById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ScheduledReportSnapshot>()
            .HasOne(r => r.Project)
            .WithMany()
            .HasForeignKey(r => r.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    /// <summary>
    /// Marks a soft-deletable entity as deleted without triggering EF Core relationship severing on tracked dependents.
    /// </summary>
    public void SoftDelete<TEntity>(TEntity entity, int? deletedById = null) where TEntity : class, ISoftDeletable
    {
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;
        Update(entity);
    }

    public override int SaveChanges()
    {
        ApplyAuditAndSoftDeleteRules();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditAndSoftDeleteRules();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditAndSoftDeleteRules()
    {
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is IAuditableTimestamps auditable)
            {
                if (entry.State == EntityState.Added)
                {
                    auditable.CreatedAt = now;
                    auditable.UpdatedAt = now;
                }
                else if (entry.State == EntityState.Modified)
                {
                    auditable.UpdatedAt = now;
                }
            }

            // Convert hard deletes on soft-deletable entities into hidden soft deletes.
            if (entry.State == EntityState.Deleted && entry.Entity is ISoftDeletable softDeletable)
            {
                entry.State = EntityState.Modified;
                softDeletable.IsDeleted = true;
                softDeletable.DeletedAt = now;
            }
        }
    }
}
