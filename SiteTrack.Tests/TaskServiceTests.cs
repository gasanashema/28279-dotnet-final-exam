using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Controllers;
using SiteTrack.Data;
using SiteTrack.Models;
using SiteTrack.Security;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Tests;

public class TaskServiceTests
{
    private static SiteTrackDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<SiteTrackDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new SiteTrackDbContext(options);
    }

    private static IList<ValidationResult> Validate(object model)
    {
        var ctx = new ValidationContext(model);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, ctx, results, validateAllProperties: true);

        if (model is IValidatableObject validatable)
        {
            results.AddRange(validatable.Validate(ctx));
        }

        return results;
    }

    private static ProjectTask MakeTask(
        int id = 1,
        string status = "Pending",
        DateTime? startDate = null,
        DateTime? dueDate = null,
        int? assignedToUserId = 1)
    {
        var today = DateTime.UtcNow.Date;
        return new ProjectTask
        {
            Id = id,
            ProjectId = 1,
            AssignedToUserId = assignedToUserId,
            CreatedById = 1,
            Title = $"Task {id}",
            Priority = "Medium",
            Status = status,
            StartDate = startDate ?? today,
            DueDate = dueDate ?? today.AddDays(7),
            CompletionPercentage = status == "Completed" ? 100 : 0
        };
    }

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext ctx) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext ctx, IDictionary<string, object> values) { }
    }

    private sealed class StubNotificationService : INotificationService
    {
        private readonly SiteTrackDbContext _ctx;
        public int CallCount { get; private set; }

        public StubNotificationService(SiteTrackDbContext ctx)
        {
            _ctx = ctx;
        }

        public async Task<NotificationLog> NotifyAsync(
            int userId,
            string eventType,
            string message,
            string channel = "System",
            string? emailSubject = null,
            string? recipientEmail = null,
            string? emailHtmlBody = null,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            var log = new NotificationLog
            {
                UserId = userId,
                EventType = eventType,
                Message = message,
                Channel = channel,
                Status = "Sent",
                CreatedAt = DateTime.UtcNow
            };
            _ctx.NotificationLogs.Add(log);
            await _ctx.SaveChangesAsync(cancellationToken);
            return log;
        }

        public Task<NotificationLog> QueueEmailNotificationAsync(
            int userId, string eventType, string message, string emailSubject,
            string recipientEmail, string emailHtmlBody, CancellationToken cancellationToken = default)
            => NotifyAsync(userId, eventType, message, "Email", emailSubject, recipientEmail, emailHtmlBody, cancellationToken);

        public Task<List<NotificationLog>> GetNotificationsAsync(int? userId = null, string? eventType = null, string? status = null, int take = 100, CancellationToken cancellationToken = default)
            => Task.FromResult(new List<NotificationLog>());

        public Task<int> GetUnreadCountAsync(int? userId = null, CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<bool> MarkAsReadAsync(int notificationId, int? userId = null, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<int> MarkAllAsReadAsync(int? userId = null, CancellationToken cancellationToken = default)
            => Task.FromResult(0);
    }

    private static TasksController BuildController(
        SiteTrackDbContext ctx,
        int userId = 1,
        string role = "Admin")
    {
        var auditService = new AuditService(ctx);
        var projectScopeService = new ProjectScopeService(ctx);
        var taskService = new TaskService(ctx);
        var permissionService = new PermissionService(ctx, auditService);

        var controller = new TasksController(ctx, projectScopeService, taskService, auditService, permissionService);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role),
            new Claim(ClaimTypes.Name, "testuser")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
        controller.TempData = new TempDataDictionary(controller.ControllerContext.HttpContext, new StubTempDataProvider());
        return controller;
    }

    // ─── ViewModel validation ─────────────────────────────────────────────────

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(999)]
    public void TaskFormViewModel_CompletionPercentageOutOfRange_FailsValidation(int pct)
    {
        var vm = new TaskFormViewModel
        {
            ProjectId = 1,
            Title = "Foundation pour",
            Priority = "Medium",
            Status = "Pending",
            StartDate = DateTime.UtcNow.Date,
            DueDate = DateTime.UtcNow.Date.AddDays(5),
            CompletionPercentage = pct
        };
        var results = Validate(vm);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(TaskFormViewModel.CompletionPercentage)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(100)]
    public void TaskFormViewModel_CompletionPercentageInRange_PassesValidation(int pct)
    {
        var vm = new TaskFormViewModel
        {
            ProjectId = 1,
            Title = "Foundation pour",
            Priority = "Medium",
            Status = "Pending",
            StartDate = DateTime.UtcNow.Date,
            DueDate = DateTime.UtcNow.Date.AddDays(5),
            CompletionPercentage = pct
        };
        var results = Validate(vm);
        Assert.DoesNotContain(results, r => r.MemberNames.Contains(nameof(TaskFormViewModel.CompletionPercentage)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void TaskFormViewModel_DueDateBeforeStartDate_FailsValidation(int daysEarlier)
    {
        var start = DateTime.UtcNow.Date.AddDays(10);
        var vm = new TaskFormViewModel
        {
            ProjectId = 1,
            Title = "Site clearing",
            Priority = "High",
            Status = "Pending",
            StartDate = start,
            DueDate = start.AddDays(-daysEarlier),
            CompletionPercentage = 0
        };
        var results = Validate(vm);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(TaskFormViewModel.DueDate)));
    }

    [Fact]
    public void TaskFormViewModel_DueDateEqualsStartDate_PassesValidation()
    {
        var date = DateTime.UtcNow.Date.AddDays(10);
        var vm = new TaskFormViewModel
        {
            ProjectId = 1,
            Title = "Safety briefing",
            Priority = "Low",
            Status = "Pending",
            StartDate = date,
            DueDate = date,
            CompletionPercentage = 0
        };
        var results = Validate(vm);
        Assert.DoesNotContain(results, r => r.MemberNames.Contains(nameof(TaskFormViewModel.DueDate)));
    }

    [Fact]
    public void TaskFormViewModel_DueDateAfterStartDate_PassesValidation()
    {
        var start = DateTime.UtcNow.Date;
        var vm = new TaskFormViewModel
        {
            ProjectId = 1,
            Title = "Roof installation",
            Priority = "Critical",
            Status = "InProgress",
            StartDate = start,
            DueDate = start.AddDays(14),
            CompletionPercentage = 25
        };
        var results = Validate(vm);
        Assert.DoesNotContain(results, r => r.MemberNames.Contains(nameof(TaskFormViewModel.DueDate)));
    }

    // ─── GetDeadlineState unit tests ──────────────────────────────────────────

    [Fact]
    public void GetDeadlineState_CompletedTask_ReturnsCompleted()
    {
        using var ctx = CreateContext(Guid.NewGuid().ToString());
        var svc = new TaskService(ctx);
        var task = MakeTask(status: "Completed", dueDate: DateTime.UtcNow.Date.AddDays(-3));
        Assert.Equal(TaskDeadlineState.Completed, svc.GetDeadlineState(task));
    }

    [Fact]
    public void GetDeadlineState_OverdueTask_ReturnsOverdue()
    {
        using var ctx = CreateContext(Guid.NewGuid().ToString());
        var svc = new TaskService(ctx);
        var task = MakeTask(status: "Pending", dueDate: DateTime.UtcNow.Date.AddDays(-1));
        Assert.Equal(TaskDeadlineState.Overdue, svc.GetDeadlineState(task));
    }

    [Fact]
    public void GetDeadlineState_DueTodayTask_ReturnsApproaching()
    {
        using var ctx = CreateContext(Guid.NewGuid().ToString());
        var svc = new TaskService(ctx);
        var task = MakeTask(status: "InProgress", dueDate: DateTime.UtcNow.Date);
        Assert.Equal(TaskDeadlineState.Approaching, svc.GetDeadlineState(task));
    }

    [Fact]
    public void GetDeadlineState_DueFarFutureTask_ReturnsOnTrack()
    {
        using var ctx = CreateContext(Guid.NewGuid().ToString());
        var svc = new TaskService(ctx);
        var task = MakeTask(status: "Pending", dueDate: DateTime.UtcNow.Date.AddDays(10));
        Assert.Equal(TaskDeadlineState.OnTrack, svc.GetDeadlineState(task));
    }

    [Fact]
    public void GetDeadlineState_DueInExactly48Hours_ReturnsApproaching()
    {
        using var ctx = CreateContext(Guid.NewGuid().ToString());
        var svc = new TaskService(ctx);
        var reference = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var task = MakeTask(status: "Pending", dueDate: reference.Date.AddDays(2));
        Assert.Equal(TaskDeadlineState.Approaching, svc.GetDeadlineState(task, reference));
    }

    [Fact]
    public void GetDeadlineState_DueIn3Days_ReturnsOnTrack()
    {
        using var ctx = CreateContext(Guid.NewGuid().ToString());
        var svc = new TaskService(ctx);
        var reference = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var task = MakeTask(status: "Pending", dueDate: reference.Date.AddDays(3));
        Assert.Equal(TaskDeadlineState.OnTrack, svc.GetDeadlineState(task, reference));
    }

    // ─── ScanAndNotify integration test ───────────────────────────────────────

    [Fact]
    public async Task ScanAndNotify_IdentifiesOverdueAndApproachingTasks_AndDeduplicates()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var ctx = CreateContext(dbName);

        var user = new User
        {
            Id = 1,
            FullName = "Site Admin",
            Username = "admin",
            Email = "admin@test.com",
            PasswordHash = "x",
            Role = "Admin",
            Status = "Active"
        };
        ctx.Users.Add(user);

        var project = new Project
        {
            Id = 1,
            ProjectName = "Phase20 Test Site",
            Location = "Kigali",
            StartDate = DateTime.UtcNow.Date.AddDays(-30),
            ExpectedEndDate = DateTime.UtcNow.Date.AddDays(60),
            Status = "Active",
            CreatedById = 1
        };
        ctx.Projects.Add(project);

        var reference = DateTime.UtcNow;
        var tasks = new[]
        {
            MakeTask(id: 10, status: "Pending",    dueDate: reference.Date.AddDays(-2), assignedToUserId: 1),
            MakeTask(id: 11, status: "InProgress", dueDate: reference.Date,             assignedToUserId: 1),
            MakeTask(id: 12, status: "Pending",    dueDate: reference.Date.AddDays(10), assignedToUserId: 1),
            MakeTask(id: 13, status: "Completed",  dueDate: reference.Date.AddDays(-5), assignedToUserId: 1)
        };
        ctx.ProjectTasks.AddRange(tasks);
        await ctx.SaveChangesAsync();

        var notifier = new StubNotificationService(ctx);
        var svc = new TaskService(ctx, notifier);

        var firstCount = await svc.ScanAndNotifyUpcomingAndOverdueTasksAsync(asOfUtc: reference);
        Assert.True(firstCount >= 2);
        Assert.True(notifier.CallCount >= 2);

        // Repeat scan on the same day should deduplicate
        var secondCount = await svc.ScanAndNotifyUpcomingAndOverdueTasksAsync(asOfUtc: reference);
        Assert.Equal(0, secondCount);
    }

    // ─── Controller access control ────────────────────────────────────────────

    [Fact]
    public async Task TasksController_SiteManager_CannotCreateTaskOnUnassignedProject()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var ctx = CreateContext(dbName);

        ctx.Users.Add(new User
        {
            Id = 99,
            FullName = "Site Manager",
            Username = "sm99",
            PasswordHash = "x",
            Email = "sm99@test.com",
            Role = "SiteManager",
            Status = "Active"
        });
        ctx.Projects.Add(new Project
        {
            Id = 10,
            ProjectName = "Unassigned Site",
            Location = "Musanze",
            StartDate = DateTime.UtcNow.Date,
            ExpectedEndDate = DateTime.UtcNow.Date.AddDays(30),
            Status = "Active",
            CreatedById = 1
        });
        await ctx.SaveChangesAsync();

        var controller = BuildController(ctx, userId: 99, role: "SiteManager");

        var model = new TaskFormViewModel
        {
            ProjectId = 10,
            Title = "Unauthorized Task",
            Priority = "High",
            Status = "Pending",
            StartDate = DateTime.UtcNow.Date,
            DueDate = DateTime.UtcNow.Date.AddDays(3)
        };

        var result = await controller.Create(model);
        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task TasksController_AuthorizedUser_GetsCreateView()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var ctx = CreateContext(dbName);

        ctx.Users.Add(new User
        {
            Id = 2,
            FullName = "Task Manager",
            Username = "taskmanager",
            PasswordHash = "x",
            Email = "taskmanager@test.com",
            Role = "SiteManager",
            Status = "Active"
        });
        ctx.UserPermissions.Add(new UserPermission
        {
            UserId = 2,
            PermissionKey = PermissionCatalog.CanManageTasks,
            IsGranted = true
        });
        await ctx.SaveChangesAsync();

        var controller = BuildController(ctx, userId: 2, role: "SiteManager");

        var result = await controller.Create((int?)null);
        Assert.IsType<ViewResult>(result);
    }
}
