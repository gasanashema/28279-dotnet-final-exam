namespace SiteTrack.Security;

public record PermissionDefinition(
    string Key,
    string Label,
    string Category,
    string Description,
    bool DefaultForSiteManager);

/// <summary>
/// Central registry of granular permissions enforced across SiteTrack controllers and UI actions.
/// </summary>
public static class PermissionCatalog
{
    public const string CanManageUsers = "CanManageUsers";
    public const string CanManageProjects = "CanManageProjects";
    public const string CanManageCatalog = "CanManageCatalog";
    public const string CanManageSuppliers = "CanManageSuppliers";
    public const string CanRecordPurchases = "CanRecordPurchases";
    public const string CanAdjustStock = "CanAdjustStock";
    public const string CanRecordUsage = "CanRecordUsage";
    public const string CanTransferMaterials = "CanTransferMaterials";
    public const string CanLogWastage = "CanLogWastage";
    public const string CanApprovePayments = "CanApprovePayments";
    public const string CanManageTasks = "CanManageTasks";
    public const string CanExportReports = "CanExportReports";

    public static readonly IReadOnlyList<PermissionDefinition> All =
    [
        new(CanManageUsers, "Manage Users & Permissions", "Administration", "Create, edit, deactivate, or delete user accounts and permissions.", false),
        new(CanManageProjects, "Manage Projects & Assignments", "Administration", "Create/edit construction sites and assign Site Managers.", false),
        new(CanManageCatalog, "Manage Material Catalog & Worker Types", "Administration", "Create/edit material categories, materials, and worker types.", false),
        new(CanManageSuppliers, "Manage Supplier Directory", "Supply Chain", "Create, edit, and deactivate construction material suppliers.", false),
        new(CanRecordPurchases, "Record Material Purchases", "Supply Chain", "Log site material purchases and update weighted average prices.", true),
        new(CanAdjustStock, "Adjust Physical Stock Counts", "Supply Chain", "Record physical stock ADJUSTMENT entries and edit reorder thresholds.", false),
        new(CanRecordUsage, "Record Daily Material Usage", "Supply Chain", "Log daily site material consumption against available stock.", true),
        new(CanTransferMaterials, "Transfer Materials Between Sites", "Supply Chain", "Move stock atomically from one project to another.", false),
        new(CanLogWastage, "Log Material Wastage", "Supply Chain", "Record damaged/wasted materials with supporting evidence.", true),
        new(CanApprovePayments, "Approve & Settle Worker Payments", "Labor & Operations", "Create daily wage payouts and settle pending payments to Paid.", true),
        new(CanManageTasks, "Assign & Update Project Tasks", "Labor & Operations", "Create project tasks, set due dates, and update completion %.", true),
        new(CanExportReports, "Generate & Export Reports", "Analytics & Exports", "Download operational reports in PDF, Excel, and CSV formats.", true)
    ];

    public static IReadOnlyList<string> GetDefaultsForRole(string role)
    {
        if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            return All.Select(p => p.Key).ToList();
        }

        return All.Where(p => p.DefaultForSiteManager).Select(p => p.Key).ToList();
    }
}
