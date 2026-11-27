using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private static readonly string[] AllowedRoles = ["Admin", "SiteManager"];
    private static readonly string[] AllowedStatuses = ["Active", "Inactive"];

    private readonly SiteTrackDbContext _context;
    private readonly IAuditService _auditService;
    private readonly IPermissionService _permissionService;

    public UsersController(
        SiteTrackDbContext context,
        IAuditService auditService,
        IPermissionService? permissionService = null)
    {
        _context = context;
        _auditService = auditService;
        _permissionService = permissionService ?? new PermissionService(context, auditService);
    }

    private int? GetCurrentUserId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? role, string? status)
    {
        var query = _context.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.FullName.Contains(term) ||
                u.Username.Contains(term) ||
                u.Email.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            query = query.Where(u => u.Role == role);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(u => u.Status == status);
        }

        var users = await query
            .OrderBy(u => u.FullName)
            .Select(u => new UserListItemViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Username = u.Username,
                Email = u.Email,
                Role = u.Role,
                Phone = u.Phone,
                Status = u.Status,
                AssignedProjectsCount = u.ProjectAssignments.Count(pm => pm.Status == "Active"),
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return View(new UsersIndexViewModel
        {
            Search = search,
            Role = role,
            Status = status,
            Users = users
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        var projects = await _context.ProjectManagers
            .AsNoTracking()
            .Where(pm => pm.UserId == id && pm.Status == "Active" && pm.Project != null)
            .Select(pm => pm.Project!.ProjectName)
            .ToListAsync();

        var logs = await _auditService.QueryAsync(actorUserId: id, take: 15);

        return View(new UserDetailsViewModel
        {
            User = user,
            AssignedProjects = projects,
            RecentAuditLogs = logs
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new UserCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserCreateViewModel model)
    {
        NormalizeRoleAndStatus(model.Role, model.Status);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var username = model.Username.Trim();
        var email = model.Email.Trim();

        // Check across all DB rows (including soft-deleted) to respect unique DB constraints cleanly.
        var usernameExists = await _context.Users.IgnoreQueryFilters()
            .AnyAsync(u => u.Username == username);
        if (usernameExists)
        {
            ModelState.AddModelError(nameof(model.Username), "This username is already taken.");
        }

        var emailExists = await _context.Users.IgnoreQueryFilters()
            .AnyAsync(u => u.Email == email);
        if (emailExists)
        {
            ModelState.AddModelError(nameof(model.Email), "This email address is already registered.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new User
        {
            FullName = model.FullName.Trim(),
            Username = username,
            Email = email,
            Phone = model.Phone?.Trim(),
            Role = model.Role,
            Status = model.Status,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password)
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        await _permissionService.EnsureDefaultPermissionsAsync(user.Id, user.Role);

        await _auditService.RecordAsync(
            GetCurrentUserId(),
            "Create",
            "User",
            user.Id,
            $"Created user '{user.Username}' ({user.Role}, {user.Status}).");

        TempData["Success"] = $"User '{user.FullName}' created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        return View(new UserEditViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.Username,
            Email = user.Email,
            Phone = user.Phone,
            Role = user.Role,
            Status = user.Status
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserEditViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        NormalizeRoleAndStatus(model.Role, model.Status);

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        var currentUserId = GetCurrentUserId();
        if (currentUserId == id && !string.Equals(model.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.Status), "You cannot deactivate your own active Admin account.");
        }

        if (currentUserId == id && !string.Equals(model.Role, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.Role), "You cannot remove your own Admin role.");
        }

        var username = model.Username.Trim();
        var email = model.Email.Trim();

        if (await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id != id && u.Username == username))
        {
            ModelState.AddModelError(nameof(model.Username), "This username is already taken by another user.");
        }

        if (await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id != id && u.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "This email address is already registered to another user.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.Username = username;
        user.Email = email;
        user.Phone = model.Phone?.Trim();
        user.Role = model.Role;
        user.Status = model.Status;

        if (!string.IsNullOrWhiteSpace(model.NewPassword))
        {
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
        }

        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            currentUserId,
            "Update",
            "User",
            user.Id,
            $"Updated user '{user.Username}' ({user.Role}, {user.Status}).");

        TempData["Success"] = $"User '{user.FullName}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        var currentUserId = GetCurrentUserId();
        if (currentUserId == id && user.Status == "Active")
        {
            TempData["Error"] = "You cannot deactivate your own currently signed-in account.";
            return RedirectToAction(nameof(Index));
        }

        user.Status = user.Status == "Active" ? "Inactive" : "Active";
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            currentUserId,
            "StatusChange",
            "User",
            user.Id,
            $"Changed user '{user.Username}' status to {user.Status}.");

        TempData["Success"] = $"User '{user.FullName}' is now {user.Status}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        return View(user);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        var currentUserId = GetCurrentUserId();
        if (currentUserId == id)
        {
            TempData["Error"] = "You cannot delete your own currently signed-in account.";
            return RedirectToAction(nameof(Index));
        }

        user.Status = "Inactive";
        _context.SoftDelete(user, currentUserId);
        await _context.SaveChangesAsync();

        await _auditService.RecordAsync(
            currentUserId,
            "SoftDelete",
            "User",
            user.Id,
            $"Removed user account '{user.Username}'.");

        TempData["Success"] = $"User '{user.FullName}' has been removed.";
        return RedirectToAction(nameof(Index));
    }

    private void NormalizeRoleAndStatus(string role, string status)
    {
        if (!AllowedRoles.Contains(role))
        {
            ModelState.AddModelError(nameof(UserCreateViewModel.Role), "Invalid role selected.");
        }

        if (!AllowedStatuses.Contains(status))
        {
            ModelState.AddModelError(nameof(UserCreateViewModel.Status), "Invalid status selected.");
        }
    }
}
