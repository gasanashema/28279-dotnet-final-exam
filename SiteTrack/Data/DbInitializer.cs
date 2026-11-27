using Microsoft.EntityFrameworkCore;
using SiteTrack.Models;
using SiteTrack.Security;

namespace SiteTrack.Data;

/// <summary>
/// Idempotent database seeder preparing realistic sample data for SiteTrack demonstration and testing.
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(SiteTrackDbContext context)
    {
        if (await context.Users.IgnoreQueryFilters().AnyAsync())
        {
            // Ensure seeded demo accounts use the configured real emails for OTP testing.
            var existingAdmin = await context.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Username == "admin" && u.Email == "admin@sitetrack.local");
            if (existingAdmin != null)
            {
                existingAdmin.Email = "philbertshemagasana@gmail.com";
            }

            var existingManager = await context.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Username == "jmugisha" && u.Email == "jmugisha@sitetrack.local");
            if (existingManager != null)
            {
                existingManager.Email = "philbert.28279@auca.ac.rw";
            }

            if (existingAdmin != null || existingManager != null)
            {
                await context.SaveChangesAsync();
            }

            await SeedDefaultPermissionsAsync(context);
            return;
        }

        var today = DateTime.UtcNow.Date;

        // 1. Users (Admin + 2 Site Managers)
        var admin = new User
        {
            FullName = "Shema Philbert Gasana",
            Username = "admin",
            Email = "philbertshemagasana@gmail.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            Role = "Admin",
            Phone = "+250788000001",
            Status = "Active"
        };

        var manager1 = new User
        {
            FullName = "Jean Bosco Mugisha",
            Username = "jmugisha",
            Email = "philbert.28279@auca.ac.rw",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager@123"),
            Role = "SiteManager",
            Phone = "+250788000002",
            Status = "Active"
        };

        var manager2 = new User
        {
            FullName = "Aline Uwimana",
            Username = "auwimana",
            Email = "auwimana@sitetrack.local",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager@123"),
            Role = "SiteManager",
            Phone = "+250788000003",
            Status = "Active"
        };

        context.Users.AddRange(admin, manager1, manager2);
        await context.SaveChangesAsync();

        // 2. Projects
        var kigaliTower = new Project
        {
            ProjectName = "Kigali Heights Commercial Annex",
            Location = "Kigali - Gasabo",
            Description = "Four-story commercial office annex including reinforced concrete frame and MEP fit-out.",
            StartDate = today.AddDays(-30),
            ExpectedEndDate = today.AddDays(150),
            Status = "Ongoing",
            Budget = 85000000m,
            CreatedById = admin.Id
        };

        var nyamataClinic = new Project
        {
            ProjectName = "Nyamata Community Health Wing",
            Location = "Bugesera - Nyamata",
            Description = "Outpatient maternity and pharmacy wing construction.",
            StartDate = today.AddDays(-15),
            ExpectedEndDate = today.AddDays(110),
            Status = "Ongoing",
            Budget = 42000000m,
            CreatedById = admin.Id
        };

        context.Projects.AddRange(kigaliTower, nyamataClinic);
        await context.SaveChangesAsync();

        // 3. Project Manager Assignments
        context.ProjectManagers.AddRange(
            new ProjectManager { ProjectId = kigaliTower.Id, UserId = manager1.Id, AssignedDate = today.AddDays(-30), Status = "Active" },
            new ProjectManager { ProjectId = nyamataClinic.Id, UserId = manager2.Id, AssignedDate = today.AddDays(-15), Status = "Active" }
        );

        // 4. Material Categories & Materials
        var structural = new MaterialCategory { CategoryName = "Structural & Masonry", Description = "Cement, rebar, aggregates, and blocks." };
        var electrical = new MaterialCategory { CategoryName = "Electrical Supplies", Description = "Cables, breakers, conduits, and panels." };
        var plumbing = new MaterialCategory { CategoryName = "Plumbing Materials", Description = "PVC pipes, fittings, valves, and tanks." };

        context.MaterialCategories.AddRange(structural, electrical, plumbing);
        await context.SaveChangesAsync();

        var cement = new Material { CategoryId = structural.Id, MaterialName = "Portland Cement (50kg Bag)", Unit = "Bag", CurrentPrice = 11500m, Description = "CEM II 42.5N", Status = "Active" };
        var rebar = new Material { CategoryId = structural.Id, MaterialName = "Deformed Steel Rebar 12mm", Unit = "Bar", CurrentPrice = 9200m, Description = "12m ribbed steel bar", Status = "Active" };
        var cable = new Material { CategoryId = electrical.Id, MaterialName = "Armored Copper Cable 2.5mm", Unit = "Roll", CurrentPrice = 48000m, Description = "100m coil", Status = "Active" };
        var pvcPipe = new Material { CategoryId = plumbing.Id, MaterialName = "PVC Pressure Pipe 110mm", Unit = "Piece", CurrentPrice = 14500m, Description = "6m standard length", Status = "Active" };

        context.Materials.AddRange(cement, rebar, cable, pvcPipe);
        await context.SaveChangesAsync();

        // 5. Suppliers
        var rwandaBuildSupply = new Supplier
        {
            SupplierName = "Rwanda Build Supply Ltd",
            ContactPerson = "Eric Ndayisenga",
            Phone = "+250788200100",
            Email = "sales@rwandabuild.local",
            Location = "Kigali - Gikondo",
            MaterialsSupplied = "Cement, Rebar, Aggregates",
            Status = "Active"
        };

        var voltPipe = new Supplier
        {
            SupplierName = "Volt & Pipe Depot",
            ContactPerson = "Diane Mukamana",
            Phone = "+250788200200",
            Email = "orders@voltpipe.local",
            Location = "Kigali - Nyabugogo",
            MaterialsSupplied = "Electrical Cables, PVC Pipes",
            Status = "Active"
        };

        context.Suppliers.AddRange(rwandaBuildSupply, voltPipe);
        await context.SaveChangesAsync();

        // 6. Sample Purchases, Stock & Movements
        var purchase1 = new MaterialPurchase
        {
            ProjectId = kigaliTower.Id,
            MaterialId = cement.Id,
            SupplierId = rwandaBuildSupply.Id,
            SupplierName = rwandaBuildSupply.SupplierName,
            Quantity = 200m,
            UnitPrice = 11200m,
            TotalPrice = 2240000m,
            PurchaseDate = today.AddDays(-10),
            RecordedById = admin.Id
        };

        var purchase2 = new MaterialPurchase
        {
            ProjectId = kigaliTower.Id,
            MaterialId = rebar.Id,
            SupplierId = rwandaBuildSupply.Id,
            SupplierName = rwandaBuildSupply.SupplierName,
            Quantity = 80m,
            UnitPrice = 9200m,
            TotalPrice = 736000m,
            PurchaseDate = today.AddDays(-8),
            RecordedById = manager1.Id
        };

        var purchase3 = new MaterialPurchase
        {
            ProjectId = nyamataClinic.Id,
            MaterialId = pvcPipe.Id,
            SupplierId = voltPipe.Id,
            SupplierName = voltPipe.SupplierName,
            Quantity = 18m,
            UnitPrice = 14500m,
            TotalPrice = 261000m,
            PurchaseDate = today.AddDays(-5),
            RecordedById = manager2.Id
        };

        context.MaterialPurchases.AddRange(purchase1, purchase2, purchase3);
        await context.SaveChangesAsync();

        var usage1 = new MaterialUsage
        {
            ProjectId = kigaliTower.Id,
            MaterialId = cement.Id,
            QuantityUsed = 45m,
            UnitPrice = 11200m,
            TotalCost = 504000m,
            UsageDate = today.AddDays(-3),
            ActivityDescription = "Ground floor slab and column footing concrete pour.",
            RecordedById = manager1.Id
        };

        var usage2 = new MaterialUsage
        {
            ProjectId = nyamataClinic.Id,
            MaterialId = pvcPipe.Id,
            QuantityUsed = 12m,
            UnitPrice = 14500m,
            TotalCost = 174000m,
            UsageDate = today.AddDays(-2),
            ActivityDescription = "Main drainage trench piping.",
            RecordedById = manager2.Id
        };

        context.MaterialUsages.AddRange(usage1, usage2);
        await context.SaveChangesAsync();

        context.ProjectMaterialStocks.AddRange(
            new ProjectMaterialStock { ProjectId = kigaliTower.Id, MaterialId = cement.Id, QuantityAvailable = 155m, MinimumQuantity = 40m, AverageUnitPrice = 11200m },
            new ProjectMaterialStock { ProjectId = kigaliTower.Id, MaterialId = rebar.Id, QuantityAvailable = 80m, MinimumQuantity = 25m, AverageUnitPrice = 9200m },
            new ProjectMaterialStock { ProjectId = nyamataClinic.Id, MaterialId = pvcPipe.Id, QuantityAvailable = 6m, MinimumQuantity = 10m, AverageUnitPrice = 14500m }
        );

        context.MaterialStockMovements.AddRange(
            new MaterialStockMovement { ProjectId = kigaliTower.Id, MaterialId = cement.Id, MovementType = "IN", Quantity = 200m, UnitPrice = 11200m, TotalPrice = 2240000m, MovementDate = today.AddDays(-10), Description = "Initial cement delivery", ReferenceType = "purchase", ReferenceId = purchase1.Id, RecordedById = admin.Id },
            new MaterialStockMovement { ProjectId = kigaliTower.Id, MaterialId = rebar.Id, MovementType = "IN", Quantity = 80m, UnitPrice = 9200m, TotalPrice = 736000m, MovementDate = today.AddDays(-8), Description = "Rebar batch delivery", ReferenceType = "purchase", ReferenceId = purchase2.Id, RecordedById = manager1.Id },
            new MaterialStockMovement { ProjectId = nyamataClinic.Id, MaterialId = pvcPipe.Id, MovementType = "IN", Quantity = 18m, UnitPrice = 14500m, TotalPrice = 261000m, MovementDate = today.AddDays(-5), Description = "Plumbing pipes delivery", ReferenceType = "purchase", ReferenceId = purchase3.Id, RecordedById = manager2.Id },
            new MaterialStockMovement { ProjectId = kigaliTower.Id, MaterialId = cement.Id, MovementType = "OUT", Quantity = 45m, UnitPrice = 11200m, TotalPrice = 504000m, MovementDate = today.AddDays(-3), Description = "Ground floor slab pour", ReferenceType = "usage", ReferenceId = usage1.Id, RecordedById = manager1.Id },
            new MaterialStockMovement { ProjectId = nyamataClinic.Id, MaterialId = pvcPipe.Id, MovementType = "OUT", Quantity = 12m, UnitPrice = 14500m, TotalPrice = 174000m, MovementDate = today.AddDays(-2), Description = "Drainage trench installation", ReferenceType = "usage", ReferenceId = usage2.Id, RecordedById = manager2.Id }
        );

        // 7. Worker Types, Daily Workers (Umubyizi), Attendance & Payments
        var masonType = new WorkerType { TypeName = "Mason", DefaultDailyRate = 8000m, Description = "Skilled bricklaying and concrete finishing." };
        var helperType = new WorkerType { TypeName = "Helper (Umubyizi)", DefaultDailyRate = 3500m, Description = "General site assistance and material handling." };
        var electricianType = new WorkerType { TypeName = "Electrician", DefaultDailyRate = 10000m, Description = "Conduit and wiring installation." };

        context.WorkerTypes.AddRange(masonType, helperType, electricianType);
        await context.SaveChangesAsync();

        var worker1 = new SiteWorker { WorkerTypeId = masonType.Id, FullName = "Emmanuel Habimana", Phone = "+250788300101", DailyRate = 8500m, Status = "Active" };
        var worker2 = new SiteWorker { WorkerTypeId = helperType.Id, FullName = "Patrick Niyonzima", Phone = "+250788300102", DailyRate = 3500m, Status = "Active" };
        var worker3 = new SiteWorker { WorkerTypeId = electricianType.Id, FullName = "Claudine Mukeshimana", Phone = "+250788300103", DailyRate = 10000m, Status = "Active" };

        context.SiteWorkers.AddRange(worker1, worker2, worker3);
        await context.SaveChangesAsync();

        var att1 = new WorkerAttendance { ProjectId = kigaliTower.Id, WorkerId = worker1.Id, WorkDate = today.AddDays(-1), AttendanceStatus = "Present", WorkDescription = "Column formwork alignment", RecordedById = manager1.Id };
        var att2 = new WorkerAttendance { ProjectId = kigaliTower.Id, WorkerId = worker2.Id, WorkDate = today.AddDays(-1), AttendanceStatus = "Present", WorkDescription = "Aggregate mixing and site prep", RecordedById = manager1.Id };

        context.WorkerAttendances.AddRange(att1, att2);
        await context.SaveChangesAsync();

        context.WorkerPayments.AddRange(
            new WorkerPayment { ProjectId = kigaliTower.Id, WorkerId = worker1.Id, AttendanceId = att1.Id, WorkDate = att1.WorkDate, DailyRate = worker1.DailyRate, AmountOwed = worker1.DailyRate, AmountPaid = worker1.DailyRate, PaymentStatus = "Paid", PaidById = manager1.Id, Notes = "Settled end of shift" },
            new WorkerPayment { ProjectId = kigaliTower.Id, WorkerId = worker2.Id, AttendanceId = att2.Id, WorkDate = att2.WorkDate, DailyRate = worker2.DailyRate, AmountOwed = worker2.DailyRate, AmountPaid = 0m, PaymentStatus = "Pending", Notes = "Pending weekly settlement" }
        );

        // 8. Activities, Tasks & Notifications
        context.ProjectActivities.AddRange(
            new ProjectActivity { ProjectId = kigaliTower.Id, ActivityTitle = "Ground Slab Curing & Column Formwork", ActivityDescription = "Completed 1st zone slab pour and started vertical column shuttering.", ActivityDate = today.AddDays(-1), ProgressPercentage = 42, RecordedById = manager1.Id },
            new ProjectActivity { ProjectId = nyamataClinic.Id, ActivityTitle = "Sub-base Drainage Installation", ActivityDescription = "Installed main 110mm drainage lines across north wing.", ActivityDate = today.AddDays(-2), ProgressPercentage = 28, RecordedById = manager2.Id }
        );

        context.ProjectTasks.AddRange(
            new ProjectTask { ProjectId = kigaliTower.Id, AssignedToUserId = manager1.Id, Title = "Complete 2nd Floor Slab Reinforcement Check", Description = "Verify 12mm rebar spacing before pour.", Priority = "High", StartDate = today.AddDays(-2), DueDate = today.AddDays(2), Status = "InProgress", CompletionPercentage = 60, CreatedById = admin.Id },
            new ProjectTask { ProjectId = nyamataClinic.Id, AssignedToUserId = manager2.Id, Title = "Reorder PVC Pressure Pipes 110mm", Description = "Stock below minimum threshold (6 remaining vs 10 min).", Priority = "Medium", StartDate = today.AddDays(-1), DueDate = today.AddDays(3), Status = "Pending", CompletionPercentage = 15, CreatedById = admin.Id }
        );

        context.NotificationLogs.Add(new NotificationLog
        {
            UserId = admin.Id,
            EventType = "LowStock",
            Message = "Low stock alert: PVC Pressure Pipe 110mm on Nyamata Community Health Wing is at 6 Piece(s) (minimum: 10).",
            Channel = "System",
            Status = "Sent",
            IsRead = false
        });

        await context.SaveChangesAsync();
        await SeedDefaultPermissionsAsync(context);
    }

    private static async Task SeedDefaultPermissionsAsync(SiteTrackDbContext context)
    {
        var users = await context.Users
            .AsNoTracking()
            .Select(u => new { u.Id, u.Role })
            .ToListAsync();

        var existingKeysByUser = (await context.UserPermissions
                .AsNoTracking()
                .Select(up => new { up.UserId, up.PermissionKey })
                .ToListAsync())
            .GroupBy(x => x.UserId)
            .ToDictionary(
                g => g.Key,
                g => new HashSet<string>(g.Select(x => x.PermissionKey), StringComparer.OrdinalIgnoreCase));

        var toAdd = new List<UserPermission>();
        foreach (var user in users)
        {
            existingKeysByUser.TryGetValue(user.Id, out var existingSet);
            existingSet ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var defaults = new HashSet<string>(
                PermissionCatalog.GetDefaultsForRole(user.Role),
                StringComparer.OrdinalIgnoreCase);

            foreach (var def in PermissionCatalog.All)
            {
                if (!existingSet.Contains(def.Key))
                {
                    toAdd.Add(new UserPermission
                    {
                        UserId = user.Id,
                        PermissionKey = def.Key,
                        IsGranted = defaults.Contains(def.Key)
                    });
                }
            }
        }

        if (toAdd.Count > 0)
        {
            context.UserPermissions.AddRange(toAdd);
            await context.SaveChangesAsync();
        }
    }
}
