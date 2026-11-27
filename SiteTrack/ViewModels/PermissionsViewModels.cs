using SiteTrack.Security;

namespace SiteTrack.ViewModels;

public class PermissionsOverviewViewModel
{
    public List<UserPermissionSummaryItem> Users { get; set; } = new();
    public int TotalPermissionsCount { get; set; } = PermissionCatalog.All.Count;
}

public class UserPermissionSummaryItem
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int GrantedCount { get; set; }
}

public class ManageUserPermissionsViewModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public List<PermissionToggleItem> Permissions { get; set; } = new();
}

public class PermissionToggleItem
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsGranted { get; set; }
}
