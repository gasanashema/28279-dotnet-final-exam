using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Security;
using SiteTrack.Services;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

[Authorize(Roles = "Admin")]
public class PermissionsController : Controller
{
    private readonly SiteTrackDbContext _context;
    private readonly IPermissionService _permissionService;

    public PermissionsController(SiteTrackDbContext context, IPermissionService permissionService)
    {
        _context = context;
        _permissionService = permissionService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Username,
                u.Role,
                u.Status
            })
            .ToListAsync();

        var items = new List<UserPermissionSummaryItem>();
        foreach (var u in users)
        {
            var effective = await _permissionService.GetEffectivePermissionsAsync(u.Id, u.Role);
            items.Add(new UserPermissionSummaryItem
            {
                UserId = u.Id,
                FullName = u.FullName,
                Username = u.Username,
                Role = u.Role,
                Status = u.Status,
                GrantedCount = effective.Values.Count(v => v)
            });
        }

        return View(new PermissionsOverviewViewModel { Users = items });
    }

    [HttpGet]
    public async Task<IActionResult> Manage(int id)
    {
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        var effective = await _permissionService.GetEffectivePermissionsAsync(user.Id, user.Role);

        var vm = new ManageUserPermissionsViewModel
        {
            UserId = user.Id,
            FullName = user.FullName,
            Username = user.Username,
            Role = user.Role,
            Permissions = PermissionCatalog.All.Select(def => new PermissionToggleItem
            {
                Key = def.Key,
                Label = def.Label,
                Category = def.Category,
                Description = def.Description,
                IsGranted = effective.GetValueOrDefault(def.Key)
            }).ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manage(int id, List<string>? grantedPermissions)
    {
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound();
        }

        int? actorId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : null;
        await _permissionService.UpdateUserPermissionsAsync(id, grantedPermissions ?? [], actorId);

        TempData["Success"] = $"Updated granular permissions for {user.FullName}.";
        return RedirectToAction(nameof(Manage), new { id });
    }
}
