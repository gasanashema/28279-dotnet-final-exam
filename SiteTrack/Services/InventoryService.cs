using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;

namespace SiteTrack.Services;

public record PurchaseInput(
    int ProjectId,
    int MaterialId,
    int? SupplierId,
    string? SupplierName,
    decimal Quantity,
    decimal UnitPrice,
    DateTime PurchaseDate);

public record UsageInput(
    int ProjectId,
    int MaterialId,
    decimal QuantityUsed,
    DateTime UsageDate,
    string ActivityDescription);

public record TransferInput(
    int SourceProjectId,
    int DestinationProjectId,
    int MaterialId,
    decimal Quantity,
    DateTime TransferDate,
    string? Notes);

public record WastageInput(
    int ProjectId,
    int MaterialId,
    decimal QuantityWasted,
    DateTime WastageDate,
    string Reason,
    string? EvidenceFilePath);

public record InventoryOperationResult(
    bool Success,
    string? ErrorMessage = null,
    int? EntityId = null);

public interface IInventoryService
{
    Task<InventoryOperationResult> RecordPurchaseAsync(
        PurchaseInput input,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<InventoryOperationResult> UpdatePurchaseAsync(
        int purchaseId,
        PurchaseInput input,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<InventoryOperationResult> DeletePurchaseAsync(
        int purchaseId,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<InventoryOperationResult> UpdateMinimumThresholdAsync(
        int stockId,
        decimal minimumQuantity,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<InventoryOperationResult> AdjustStockAsync(
        int stockId,
        decimal quantityDelta,
        string reason,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<InventoryOperationResult> RecordUsageAsync(
        UsageInput input,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<InventoryOperationResult> UpdateUsageAsync(
        int usageId,
        UsageInput input,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<InventoryOperationResult> DeleteUsageAsync(
        int usageId,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<InventoryOperationResult> TransferMaterialAsync(
        TransferInput input,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<InventoryOperationResult> RecordWastageAsync(
        WastageInput input,
        int actorUserId,
        CancellationToken cancellationToken = default);

    Task<InventoryOperationResult> DeleteWastageAsync(
        int wastageId,
        int actorUserId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Atomic inventory engine handling material purchases, weighted average unit price calculation,
/// threshold alerts, stock adjustments, and movement ledger tracking.
/// </summary>
public class InventoryService : IInventoryService
{
    private readonly SiteTrackDbContext _context;
    private readonly IAuditService _auditService;
    private readonly INotificationService? _notificationService;

    public InventoryService(
        SiteTrackDbContext context,
        IAuditService auditService,
        INotificationService? notificationService = null)
    {
        _context = context;
        _auditService = auditService;
        _notificationService = notificationService;
    }

    public async Task<InventoryOperationResult> RecordPurchaseAsync(
        PurchaseInput input,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (input.Quantity <= 0m)
        {
            return new InventoryOperationResult(false, "Purchase quantity must be greater than zero.");
        }

        if (input.UnitPrice <= 0m)
        {
            return new InventoryOperationResult(false, "Unit price must be greater than zero.");
        }

        var resolvedSupplierName = await ResolveSupplierNameAsync(input.SupplierId, input.SupplierName, cancellationToken);
        if (string.IsNullOrWhiteSpace(resolvedSupplierName))
        {
            return new InventoryOperationResult(false, "Select a supplier or enter the supplier name.");
        }

        var totalPrice = Math.Round(input.Quantity * input.UnitPrice, 2, MidpointRounding.AwayFromZero);

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (_context.Database.IsRelational())
        {
            tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var purchase = new MaterialPurchase
            {
                ProjectId = input.ProjectId,
                MaterialId = input.MaterialId,
                SupplierId = input.SupplierId,
                SupplierName = resolvedSupplierName,
                Quantity = input.Quantity,
                UnitPrice = input.UnitPrice,
                TotalPrice = totalPrice,
                PurchaseDate = input.PurchaseDate.Date,
                RecordedById = actorUserId
            };

            _context.MaterialPurchases.Add(purchase);
            await _context.SaveChangesAsync(cancellationToken);

            var stock = await _context.ProjectMaterialStocks
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.ProjectId == input.ProjectId && s.MaterialId == input.MaterialId, cancellationToken);

            if (stock == null)
            {
                stock = new ProjectMaterialStock
                {
                    ProjectId = input.ProjectId,
                    MaterialId = input.MaterialId,
                    QuantityAvailable = input.Quantity,
                    MinimumQuantity = 10m,
                    AverageUnitPrice = input.UnitPrice
                };
                _context.ProjectMaterialStocks.Add(stock);
            }
            else
            {
                if (stock.IsDeleted)
                {
                    stock.IsDeleted = false;
                    stock.DeletedAt = null;
                    stock.DeletedById = null;
                    stock.QuantityAvailable = 0m;
                    stock.AverageUnitPrice = 0m;
                }

                var previousQty = stock.QuantityAvailable;
                var previousAvg = stock.AverageUnitPrice;
                var newQty = previousQty + input.Quantity;

                stock.AverageUnitPrice = previousQty <= 0m
                    ? input.UnitPrice
                    : Math.Round(((previousQty * previousAvg) + (input.Quantity * input.UnitPrice)) / newQty, 2, MidpointRounding.AwayFromZero);
                stock.QuantityAvailable = newQty;
            }

            _context.MaterialStockMovements.Add(new MaterialStockMovement
            {
                ProjectId = input.ProjectId,
                MaterialId = input.MaterialId,
                MovementType = "IN",
                Quantity = input.Quantity,
                UnitPrice = input.UnitPrice,
                TotalPrice = totalPrice,
                MovementDate = input.PurchaseDate.Date,
                Description = $"Purchase #{purchase.Id} from {resolvedSupplierName}",
                ReferenceType = "purchase",
                ReferenceId = purchase.Id,
                RecordedById = actorUserId
            });

            await _context.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            await _auditService.RecordAsync(
                actorUserId,
                "Create",
                "MaterialPurchase",
                purchase.Id,
                $"Recorded purchase #{purchase.Id} (Qty: {input.Quantity:N2}, Unit: {input.UnitPrice:N2}, Total: {totalPrice:N2}) from '{resolvedSupplierName}'.",
                cancellationToken);

            return new InventoryOperationResult(true, EntityId: purchase.Id);
        }
        finally
        {
            if (tx != null)
            {
                await tx.DisposeAsync();
            }
        }
    }

    public async Task<InventoryOperationResult> UpdatePurchaseAsync(
        int purchaseId,
        PurchaseInput input,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (input.Quantity <= 0m)
        {
            return new InventoryOperationResult(false, "Purchase quantity must be greater than zero.");
        }

        if (input.UnitPrice <= 0m)
        {
            return new InventoryOperationResult(false, "Unit price must be greater than zero.");
        }

        var existing = await _context.MaterialPurchases
            .FirstOrDefaultAsync(p => p.Id == purchaseId, cancellationToken);
        if (existing == null)
        {
            return new InventoryOperationResult(false, "Purchase record not found.");
        }

        var resolvedSupplierName = await ResolveSupplierNameAsync(input.SupplierId, input.SupplierName, cancellationToken);
        if (string.IsNullOrWhiteSpace(resolvedSupplierName))
        {
            return new InventoryOperationResult(false, "Select a supplier or enter the supplier name.");
        }

        var newTotalPrice = Math.Round(input.Quantity * input.UnitPrice, 2, MidpointRounding.AwayFromZero);

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (_context.Database.IsRelational())
        {
            tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var sameProjectAndMaterial = existing.ProjectId == input.ProjectId && existing.MaterialId == input.MaterialId;
            var oldStock = await _context.ProjectMaterialStocks
                .FirstOrDefaultAsync(s => s.ProjectId == existing.ProjectId && s.MaterialId == existing.MaterialId, cancellationToken);

            if (sameProjectAndMaterial)
            {
                var currentQty = oldStock?.QuantityAvailable ?? 0m;
                var resultingQty = currentQty - existing.Quantity + input.Quantity;
                if (resultingQty < 0m)
                {
                    return new InventoryOperationResult(
                        false,
                        $"Cannot reduce quantity to {input.Quantity:N2} because project stock would become negative ({resultingQty:N2}).");
                }

                if (oldStock == null)
                {
                    oldStock = new ProjectMaterialStock
                    {
                        ProjectId = input.ProjectId,
                        MaterialId = input.MaterialId,
                        QuantityAvailable = input.Quantity,
                        MinimumQuantity = 10m,
                        AverageUnitPrice = input.UnitPrice
                    };
                    _context.ProjectMaterialStocks.Add(oldStock);
                }
                else
                {
                    var currentValue = oldStock.QuantityAvailable * oldStock.AverageUnitPrice;
                    var adjustedValue = currentValue - existing.TotalPrice + newTotalPrice;
                    oldStock.QuantityAvailable = resultingQty;
                    oldStock.AverageUnitPrice = resultingQty <= 0m
                        ? 0m
                        : adjustedValue > 0m
                            ? Math.Round(adjustedValue / resultingQty, 2, MidpointRounding.AwayFromZero)
                            : input.UnitPrice;
                }

                var qtyDelta = input.Quantity - existing.Quantity;
                if (qtyDelta != 0m || existing.UnitPrice != input.UnitPrice)
                {
                    _context.MaterialStockMovements.Add(new MaterialStockMovement
                    {
                        ProjectId = input.ProjectId,
                        MaterialId = input.MaterialId,
                        MovementType = "ADJUSTMENT",
                        Quantity = qtyDelta,
                        UnitPrice = input.UnitPrice,
                        TotalPrice = Math.Round(qtyDelta * input.UnitPrice, 2, MidpointRounding.AwayFromZero),
                        MovementDate = input.PurchaseDate.Date,
                        Description = $"Adjusted purchase #{existing.Id} (Qty: {existing.Quantity:N2} -> {input.Quantity:N2}, Unit: {input.UnitPrice:N2})",
                        ReferenceType = "purchase_edit",
                        ReferenceId = existing.Id,
                        RecordedById = actorUserId
                    });
                }
            }
            else
            {
                if (oldStock == null || oldStock.QuantityAvailable - existing.Quantity < 0m)
                {
                    var available = oldStock?.QuantityAvailable ?? 0m;
                    return new InventoryOperationResult(
                        false,
                        $"Cannot move this purchase to another project/material because {existing.Quantity:N2} has already been partially consumed (available: {available:N2}).");
                }

                var oldRemaining = oldStock.QuantityAvailable - existing.Quantity;
                var oldRemainingValue = (oldStock.QuantityAvailable * oldStock.AverageUnitPrice) - existing.TotalPrice;
                oldStock.QuantityAvailable = oldRemaining;
                oldStock.AverageUnitPrice = oldRemaining <= 0m
                    ? 0m
                    : oldRemainingValue > 0m
                        ? Math.Round(oldRemainingValue / oldRemaining, 2, MidpointRounding.AwayFromZero)
                        : oldStock.AverageUnitPrice;

                _context.MaterialStockMovements.Add(new MaterialStockMovement
                {
                    ProjectId = existing.ProjectId,
                    MaterialId = existing.MaterialId,
                    MovementType = "ADJUSTMENT",
                    Quantity = -existing.Quantity,
                    UnitPrice = existing.UnitPrice,
                    TotalPrice = -existing.TotalPrice,
                    MovementDate = DateTime.UtcNow.Date,
                    Description = $"Reversal from moved purchase #{existing.Id}",
                    ReferenceType = "purchase_edit",
                    ReferenceId = existing.Id,
                    RecordedById = actorUserId
                });

                var targetStock = await _context.ProjectMaterialStocks
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(s => s.ProjectId == input.ProjectId && s.MaterialId == input.MaterialId, cancellationToken);

                if (targetStock == null)
                {
                    _context.ProjectMaterialStocks.Add(new ProjectMaterialStock
                    {
                        ProjectId = input.ProjectId,
                        MaterialId = input.MaterialId,
                        QuantityAvailable = input.Quantity,
                        MinimumQuantity = 10m,
                        AverageUnitPrice = input.UnitPrice
                    });
                }
                else
                {
                    if (targetStock.IsDeleted)
                    {
                        targetStock.IsDeleted = false;
                        targetStock.DeletedAt = null;
                        targetStock.DeletedById = null;
                        targetStock.QuantityAvailable = 0m;
                        targetStock.AverageUnitPrice = 0m;
                    }

                    var prevQty = targetStock.QuantityAvailable;
                    var newQty = prevQty + input.Quantity;
                    targetStock.AverageUnitPrice = prevQty <= 0m
                        ? input.UnitPrice
                        : Math.Round(((prevQty * targetStock.AverageUnitPrice) + newTotalPrice) / newQty, 2, MidpointRounding.AwayFromZero);
                    targetStock.QuantityAvailable = newQty;
                }

                _context.MaterialStockMovements.Add(new MaterialStockMovement
                {
                    ProjectId = input.ProjectId,
                    MaterialId = input.MaterialId,
                    MovementType = "IN",
                    Quantity = input.Quantity,
                    UnitPrice = input.UnitPrice,
                    TotalPrice = newTotalPrice,
                    MovementDate = input.PurchaseDate.Date,
                    Description = $"Reassigned purchase #{existing.Id} from {resolvedSupplierName}",
                    ReferenceType = "purchase_edit",
                    ReferenceId = existing.Id,
                    RecordedById = actorUserId
                });
            }

            existing.ProjectId = input.ProjectId;
            existing.MaterialId = input.MaterialId;
            existing.SupplierId = input.SupplierId;
            existing.SupplierName = resolvedSupplierName;
            existing.Quantity = input.Quantity;
            existing.UnitPrice = input.UnitPrice;
            existing.TotalPrice = newTotalPrice;
            existing.PurchaseDate = input.PurchaseDate.Date;

            await _context.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            await _auditService.RecordAsync(
                actorUserId,
                "Update",
                "MaterialPurchase",
                existing.Id,
                $"Updated purchase #{existing.Id} (Qty: {existing.Quantity:N2}, Unit: {existing.UnitPrice:N2}, Total: {existing.TotalPrice:N2}).",
                cancellationToken);

            return new InventoryOperationResult(true, EntityId: existing.Id);
        }
        finally
        {
            if (tx != null)
            {
                await tx.DisposeAsync();
            }
        }
    }

    public async Task<InventoryOperationResult> DeletePurchaseAsync(
        int purchaseId,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var purchase = await _context.MaterialPurchases
            .FirstOrDefaultAsync(p => p.Id == purchaseId, cancellationToken);
        if (purchase == null)
        {
            return new InventoryOperationResult(false, "Purchase record not found.");
        }

        var stock = await _context.ProjectMaterialStocks
            .FirstOrDefaultAsync(s => s.ProjectId == purchase.ProjectId && s.MaterialId == purchase.MaterialId, cancellationToken);

        var currentQty = stock?.QuantityAvailable ?? 0m;
        var remainingQty = currentQty - purchase.Quantity;
        if (remainingQty < 0m)
        {
            return new InventoryOperationResult(
                false,
                $"Cannot delete purchase #{purchase.Id} because reversing {purchase.Quantity:N2} would leave project stock below zero (available: {currentQty:N2}).");
        }

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (_context.Database.IsRelational())
        {
            tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            if (stock != null)
            {
                var remainingValue = (stock.QuantityAvailable * stock.AverageUnitPrice) - purchase.TotalPrice;
                stock.QuantityAvailable = remainingQty;
                stock.AverageUnitPrice = remainingQty <= 0m
                    ? 0m
                    : remainingValue > 0m
                        ? Math.Round(remainingValue / remainingQty, 2, MidpointRounding.AwayFromZero)
                        : stock.AverageUnitPrice;
            }

            _context.SoftDelete(purchase, actorUserId);

            _context.MaterialStockMovements.Add(new MaterialStockMovement
            {
                ProjectId = purchase.ProjectId,
                MaterialId = purchase.MaterialId,
                MovementType = "ADJUSTMENT",
                Quantity = -purchase.Quantity,
                UnitPrice = purchase.UnitPrice,
                TotalPrice = -purchase.TotalPrice,
                MovementDate = DateTime.UtcNow.Date,
                Description = $"Reversal of deleted purchase #{purchase.Id} ({purchase.SupplierName})",
                ReferenceType = "purchase_reversal",
                ReferenceId = purchase.Id,
                RecordedById = actorUserId
            });

            await _context.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            await _auditService.RecordAsync(
                actorUserId,
                "Delete",
                "MaterialPurchase",
                purchase.Id,
                $"Soft-deleted purchase #{purchase.Id} and reversed {purchase.Quantity:N2} from project stock.",
                cancellationToken);

            if (stock != null)
            {
                await CheckAndNotifyLowStockAsync(
                    stock.ProjectId,
                    stock.MaterialId,
                    stock.QuantityAvailable,
                    stock.MinimumQuantity,
                    cancellationToken);
            }

            return new InventoryOperationResult(true, EntityId: purchase.Id);
        }
        finally
        {
            if (tx != null)
            {
                await tx.DisposeAsync();
            }
        }
    }

    public async Task<InventoryOperationResult> UpdateMinimumThresholdAsync(
        int stockId,
        decimal minimumQuantity,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (minimumQuantity < 0m)
        {
            return new InventoryOperationResult(false, "Minimum quantity threshold cannot be negative.");
        }

        var stock = await _context.ProjectMaterialStocks
            .FirstOrDefaultAsync(s => s.Id == stockId, cancellationToken);
        if (stock == null)
        {
            return new InventoryOperationResult(false, "Stock record not found.");
        }

        var previousMin = stock.MinimumQuantity;
        stock.MinimumQuantity = minimumQuantity;
        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            actorUserId,
            "UpdateThreshold",
            "ProjectMaterialStock",
            stock.Id,
            $"Updated reorder minimum from {previousMin:N2} to {minimumQuantity:N2} for project #{stock.ProjectId}, material #{stock.MaterialId}.",
            cancellationToken);

        await CheckAndNotifyLowStockAsync(
            stock.ProjectId,
            stock.MaterialId,
            stock.QuantityAvailable,
            stock.MinimumQuantity,
            cancellationToken);

        return new InventoryOperationResult(true, EntityId: stock.Id);
    }

    public async Task<InventoryOperationResult> AdjustStockAsync(
        int stockId,
        decimal quantityDelta,
        string reason,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (quantityDelta == 0m)
        {
            return new InventoryOperationResult(false, "Adjustment delta cannot be zero.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return new InventoryOperationResult(false, "Adjustment reason is required.");
        }

        var stock = await _context.ProjectMaterialStocks
            .FirstOrDefaultAsync(s => s.Id == stockId, cancellationToken);
        if (stock == null)
        {
            return new InventoryOperationResult(false, "Stock record not found.");
        }

        var newQty = stock.QuantityAvailable + quantityDelta;
        if (newQty < 0m)
        {
            return new InventoryOperationResult(
                false,
                $"Adjustment would leave negative stock ({newQty:N2}). Available quantity is {stock.QuantityAvailable:N2}.");
        }

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (_context.Database.IsRelational())
        {
            tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var previousQty = stock.QuantityAvailable;
            stock.QuantityAvailable = newQty;

            var movementTotal = Math.Round(quantityDelta * stock.AverageUnitPrice, 2, MidpointRounding.AwayFromZero);
            var trimmedReason = reason.Trim();

            _context.MaterialStockMovements.Add(new MaterialStockMovement
            {
                ProjectId = stock.ProjectId,
                MaterialId = stock.MaterialId,
                MovementType = "ADJUSTMENT",
                Quantity = quantityDelta,
                UnitPrice = stock.AverageUnitPrice,
                TotalPrice = movementTotal,
                MovementDate = DateTime.UtcNow.Date,
                Description = trimmedReason,
                ReferenceType = "stock_adjustment",
                ReferenceId = stock.Id,
                RecordedById = actorUserId
            });

            await _context.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            await _auditService.RecordAsync(
                actorUserId,
                "AdjustStock",
                "ProjectMaterialStock",
                stock.Id,
                $"Adjusted stock #{stock.Id} ({previousQty:N2} -> {newQty:N2}, delta {quantityDelta:+0.##;-0.##;0}): {trimmedReason}.",
                cancellationToken);

            await CheckAndNotifyLowStockAsync(
                stock.ProjectId,
                stock.MaterialId,
                stock.QuantityAvailable,
                stock.MinimumQuantity,
                cancellationToken);

            return new InventoryOperationResult(true, EntityId: stock.Id);
        }
        finally
        {
            if (tx != null)
            {
                await tx.DisposeAsync();
            }
        }
    }

    public async Task<InventoryOperationResult> RecordUsageAsync(
        UsageInput input,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (input.QuantityUsed <= 0m)
        {
            return new InventoryOperationResult(false, "Quantity used must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(input.ActivityDescription))
        {
            return new InventoryOperationResult(false, "Activity description is required.");
        }

        var stock = await _context.ProjectMaterialStocks
            .FirstOrDefaultAsync(s => s.ProjectId == input.ProjectId && s.MaterialId == input.MaterialId, cancellationToken);

        var available = stock?.QuantityAvailable ?? 0m;
        if (stock == null || available < input.QuantityUsed)
        {
            return new InventoryOperationResult(
                false,
                $"Insufficient project stock. Available quantity is {available:N2}, requested usage is {input.QuantityUsed:N2}.");
        }

        var unitPrice = stock.AverageUnitPrice;
        var totalCost = Math.Round(input.QuantityUsed * unitPrice, 2, MidpointRounding.AwayFromZero);
        var activity = input.ActivityDescription.Trim();

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (_context.Database.IsRelational())
        {
            tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var usage = new MaterialUsage
            {
                ProjectId = input.ProjectId,
                MaterialId = input.MaterialId,
                QuantityUsed = input.QuantityUsed,
                UnitPrice = unitPrice,
                TotalCost = totalCost,
                UsageDate = input.UsageDate.Date,
                ActivityDescription = activity,
                RecordedById = actorUserId
            };

            _context.MaterialUsages.Add(usage);
            await _context.SaveChangesAsync(cancellationToken);

            stock.QuantityAvailable -= input.QuantityUsed;

            _context.MaterialStockMovements.Add(new MaterialStockMovement
            {
                ProjectId = input.ProjectId,
                MaterialId = input.MaterialId,
                MovementType = "OUT",
                Quantity = input.QuantityUsed,
                UnitPrice = unitPrice,
                TotalPrice = totalCost,
                MovementDate = input.UsageDate.Date,
                Description = activity,
                ReferenceType = "usage",
                ReferenceId = usage.Id,
                RecordedById = actorUserId
            });

            await _context.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            await _auditService.RecordAsync(
                actorUserId,
                "Create",
                "MaterialUsage",
                usage.Id,
                $"Logged usage #{usage.Id} (Qty: {input.QuantityUsed:N2}, Cost: {totalCost:N2}) on project #{input.ProjectId}.",
                cancellationToken);

            await CheckAndNotifyLowStockAsync(
                stock.ProjectId,
                stock.MaterialId,
                stock.QuantityAvailable,
                stock.MinimumQuantity,
                cancellationToken);

            return new InventoryOperationResult(true, EntityId: usage.Id);
        }
        finally
        {
            if (tx != null)
            {
                await tx.DisposeAsync();
            }
        }
    }

    public async Task<InventoryOperationResult> UpdateUsageAsync(
        int usageId,
        UsageInput input,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (input.QuantityUsed <= 0m)
        {
            return new InventoryOperationResult(false, "Quantity used must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(input.ActivityDescription))
        {
            return new InventoryOperationResult(false, "Activity description is required.");
        }

        var existing = await _context.MaterialUsages
            .FirstOrDefaultAsync(u => u.Id == usageId, cancellationToken);
        if (existing == null)
        {
            return new InventoryOperationResult(false, "Material usage record not found.");
        }

        var trimmedActivity = input.ActivityDescription.Trim();
        var samePair = existing.ProjectId == input.ProjectId && existing.MaterialId == input.MaterialId;

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (_context.Database.IsRelational())
        {
            tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            ProjectMaterialStock targetStock;
            decimal unitPrice;

            if (samePair)
            {
                var stock = await _context.ProjectMaterialStocks
                    .FirstOrDefaultAsync(s => s.ProjectId == existing.ProjectId && s.MaterialId == existing.MaterialId, cancellationToken);
                if (stock == null)
                {
                    return new InventoryOperationResult(false, "Project stock record could not be found.");
                }

                var restoredQty = stock.QuantityAvailable + existing.QuantityUsed;
                if (restoredQty < input.QuantityUsed)
                {
                    return new InventoryOperationResult(
                        false,
                        $"Insufficient project stock for updated usage. Maximum available with current entry reversed is {restoredQty:N2}.");
                }

                stock.QuantityAvailable = restoredQty - input.QuantityUsed;
                targetStock = stock;
                unitPrice = stock.AverageUnitPrice;

                var delta = input.QuantityUsed - existing.QuantityUsed;
                if (delta != 0m)
                {
                    _context.MaterialStockMovements.Add(new MaterialStockMovement
                    {
                        ProjectId = existing.ProjectId,
                        MaterialId = existing.MaterialId,
                        MovementType = "ADJUSTMENT",
                        Quantity = -delta,
                        UnitPrice = unitPrice,
                        TotalPrice = Math.Round(-delta * unitPrice, 2, MidpointRounding.AwayFromZero),
                        MovementDate = input.UsageDate.Date,
                        Description = $"Adjusted usage #{existing.Id} ({existing.QuantityUsed:N2} -> {input.QuantityUsed:N2}): {trimmedActivity}",
                        ReferenceType = "usage_edit",
                        ReferenceId = existing.Id,
                        RecordedById = actorUserId
                    });
                }
            }
            else
            {
                var newStock = await _context.ProjectMaterialStocks
                    .FirstOrDefaultAsync(s => s.ProjectId == input.ProjectId && s.MaterialId == input.MaterialId, cancellationToken);
                if (newStock == null || newStock.QuantityAvailable < input.QuantityUsed)
                {
                    return new InventoryOperationResult(
                        false,
                        $"Insufficient stock on target project/material. Available: {(newStock?.QuantityAvailable ?? 0m):N2}.");
                }

                var oldStock = await _context.ProjectMaterialStocks
                    .FirstOrDefaultAsync(s => s.ProjectId == existing.ProjectId && s.MaterialId == existing.MaterialId, cancellationToken);
                if (oldStock != null)
                {
                    oldStock.QuantityAvailable += existing.QuantityUsed;
                }

                _context.MaterialStockMovements.Add(new MaterialStockMovement
                {
                    ProjectId = existing.ProjectId,
                    MaterialId = existing.MaterialId,
                    MovementType = "ADJUSTMENT",
                    Quantity = existing.QuantityUsed,
                    UnitPrice = existing.UnitPrice,
                    TotalPrice = existing.TotalCost,
                    MovementDate = DateTime.UtcNow.Date,
                    Description = $"Reversal from reassigned usage #{existing.Id}",
                    ReferenceType = "usage_edit",
                    ReferenceId = existing.Id,
                    RecordedById = actorUserId
                });

                newStock.QuantityAvailable -= input.QuantityUsed;
                targetStock = newStock;
                unitPrice = newStock.AverageUnitPrice;

                _context.MaterialStockMovements.Add(new MaterialStockMovement
                {
                    ProjectId = input.ProjectId,
                    MaterialId = input.MaterialId,
                    MovementType = "OUT",
                    Quantity = input.QuantityUsed,
                    UnitPrice = unitPrice,
                    TotalPrice = Math.Round(input.QuantityUsed * unitPrice, 2, MidpointRounding.AwayFromZero),
                    MovementDate = input.UsageDate.Date,
                    Description = trimmedActivity,
                    ReferenceType = "usage_edit",
                    ReferenceId = existing.Id,
                    RecordedById = actorUserId
                });
            }

            existing.ProjectId = input.ProjectId;
            existing.MaterialId = input.MaterialId;
            existing.QuantityUsed = input.QuantityUsed;
            existing.UnitPrice = unitPrice;
            existing.TotalCost = Math.Round(input.QuantityUsed * unitPrice, 2, MidpointRounding.AwayFromZero);
            existing.UsageDate = input.UsageDate.Date;
            existing.ActivityDescription = trimmedActivity;

            await _context.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            await _auditService.RecordAsync(
                actorUserId,
                "Update",
                "MaterialUsage",
                existing.Id,
                $"Updated usage #{existing.Id} (Qty: {existing.QuantityUsed:N2}, Cost: {existing.TotalCost:N2}).",
                cancellationToken);

            await CheckAndNotifyLowStockAsync(
                targetStock.ProjectId,
                targetStock.MaterialId,
                targetStock.QuantityAvailable,
                targetStock.MinimumQuantity,
                cancellationToken);

            return new InventoryOperationResult(true, EntityId: existing.Id);
        }
        finally
        {
            if (tx != null)
            {
                await tx.DisposeAsync();
            }
        }
    }

    public async Task<InventoryOperationResult> DeleteUsageAsync(
        int usageId,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var usage = await _context.MaterialUsages
            .FirstOrDefaultAsync(u => u.Id == usageId, cancellationToken);
        if (usage == null)
        {
            return new InventoryOperationResult(false, "Material usage record not found.");
        }

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (_context.Database.IsRelational())
        {
            tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var stock = await _context.ProjectMaterialStocks
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.ProjectId == usage.ProjectId && s.MaterialId == usage.MaterialId, cancellationToken);

            if (stock != null)
            {
                if (stock.IsDeleted)
                {
                    stock.IsDeleted = false;
                    stock.DeletedAt = null;
                    stock.DeletedById = null;
                }

                stock.QuantityAvailable += usage.QuantityUsed;
            }

            _context.SoftDelete(usage, actorUserId);

            _context.MaterialStockMovements.Add(new MaterialStockMovement
            {
                ProjectId = usage.ProjectId,
                MaterialId = usage.MaterialId,
                MovementType = "ADJUSTMENT",
                Quantity = usage.QuantityUsed,
                UnitPrice = usage.UnitPrice,
                TotalPrice = usage.TotalCost,
                MovementDate = DateTime.UtcNow.Date,
                Description = $"Restored stock from deleted usage #{usage.Id}",
                ReferenceType = "usage_reversal",
                ReferenceId = usage.Id,
                RecordedById = actorUserId
            });

            await _context.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            await _auditService.RecordAsync(
                actorUserId,
                "Delete",
                "MaterialUsage",
                usage.Id,
                $"Soft-deleted usage #{usage.Id} and restored {usage.QuantityUsed:N2} back to project stock.",
                cancellationToken);

            return new InventoryOperationResult(true, EntityId: usage.Id);
        }
        finally
        {
            if (tx != null)
            {
                await tx.DisposeAsync();
            }
        }
    }

    public async Task<InventoryOperationResult> TransferMaterialAsync(
        TransferInput input,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (input.SourceProjectId == input.DestinationProjectId)
        {
            return new InventoryOperationResult(false, "Source project and destination project must be different.");
        }

        if (input.Quantity <= 0m)
        {
            return new InventoryOperationResult(false, "Transfer quantity must be greater than zero.");
        }

        var sourceProject = await _context.Projects
            .AsNoTracking()
            .Where(p => p.Id == input.SourceProjectId)
            .Select(p => new { p.Id, p.ProjectName })
            .FirstOrDefaultAsync(cancellationToken);

        var destinationProject = await _context.Projects
            .AsNoTracking()
            .Where(p => p.Id == input.DestinationProjectId)
            .Select(p => new { p.Id, p.ProjectName })
            .FirstOrDefaultAsync(cancellationToken);

        if (sourceProject == null || destinationProject == null)
        {
            return new InventoryOperationResult(false, "Selected source or destination project does not exist.");
        }

        var sourceStock = await _context.ProjectMaterialStocks
            .FirstOrDefaultAsync(
                s => s.ProjectId == input.SourceProjectId && s.MaterialId == input.MaterialId,
                cancellationToken);

        var sourceAvailable = sourceStock?.QuantityAvailable ?? 0m;
        if (sourceStock == null || sourceAvailable < input.Quantity)
        {
            return new InventoryOperationResult(
                false,
                $"Insufficient stock on '{sourceProject.ProjectName}'. Available: {sourceAvailable:N2}, requested: {input.Quantity:N2}.");
        }

        var unitPrice = sourceStock.AverageUnitPrice;
        var totalValue = Math.Round(input.Quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
        var cleanedNotes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (_context.Database.IsRelational())
        {
            tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var transfer = new MaterialTransfer
            {
                SourceProjectId = input.SourceProjectId,
                DestinationProjectId = input.DestinationProjectId,
                MaterialId = input.MaterialId,
                Quantity = input.Quantity,
                UnitPriceSnapshot = unitPrice,
                TransferDate = input.TransferDate.Date,
                Notes = cleanedNotes,
                RecordedById = actorUserId
            };

            _context.MaterialTransfers.Add(transfer);
            await _context.SaveChangesAsync(cancellationToken);

            sourceStock.QuantityAvailable -= input.Quantity;

            var destinationStock = await _context.ProjectMaterialStocks
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    s => s.ProjectId == input.DestinationProjectId && s.MaterialId == input.MaterialId,
                    cancellationToken);

            if (destinationStock == null)
            {
                destinationStock = new ProjectMaterialStock
                {
                    ProjectId = input.DestinationProjectId,
                    MaterialId = input.MaterialId,
                    QuantityAvailable = input.Quantity,
                    MinimumQuantity = 10m,
                    AverageUnitPrice = unitPrice
                };
                _context.ProjectMaterialStocks.Add(destinationStock);
            }
            else
            {
                if (destinationStock.IsDeleted)
                {
                    destinationStock.IsDeleted = false;
                    destinationStock.DeletedAt = null;
                    destinationStock.DeletedById = null;
                    destinationStock.QuantityAvailable = 0m;
                    destinationStock.AverageUnitPrice = 0m;
                }

                var prevDestQty = destinationStock.QuantityAvailable;
                var newDestQty = prevDestQty + input.Quantity;
                destinationStock.AverageUnitPrice = prevDestQty <= 0m
                    ? unitPrice
                    : Math.Round(((prevDestQty * destinationStock.AverageUnitPrice) + totalValue) / newDestQty, 2, MidpointRounding.AwayFromZero);
                destinationStock.QuantityAvailable = newDestQty;
            }

            _context.MaterialStockMovements.AddRange(
                new MaterialStockMovement
                {
                    ProjectId = input.SourceProjectId,
                    MaterialId = input.MaterialId,
                    MovementType = "TRANSFER_OUT",
                    Quantity = input.Quantity,
                    UnitPrice = unitPrice,
                    TotalPrice = totalValue,
                    MovementDate = input.TransferDate.Date,
                    Description = cleanedNotes ?? $"Transfer #{transfer.Id} to {destinationProject.ProjectName}",
                    ReferenceType = "transfer",
                    ReferenceId = transfer.Id,
                    RecordedById = actorUserId
                },
                new MaterialStockMovement
                {
                    ProjectId = input.DestinationProjectId,
                    MaterialId = input.MaterialId,
                    MovementType = "TRANSFER_IN",
                    Quantity = input.Quantity,
                    UnitPrice = unitPrice,
                    TotalPrice = totalValue,
                    MovementDate = input.TransferDate.Date,
                    Description = cleanedNotes ?? $"Transfer #{transfer.Id} from {sourceProject.ProjectName}",
                    ReferenceType = "transfer",
                    ReferenceId = transfer.Id,
                    RecordedById = actorUserId
                });

            await _context.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            await _auditService.RecordAsync(
                actorUserId,
                "Transfer",
                "MaterialTransfer",
                transfer.Id,
                $"Transferred {input.Quantity:N2} of material #{input.MaterialId} from '{sourceProject.ProjectName}' to '{destinationProject.ProjectName}'.",
                cancellationToken);

            await CheckAndNotifyLowStockAsync(
                sourceStock.ProjectId,
                sourceStock.MaterialId,
                sourceStock.QuantityAvailable,
                sourceStock.MinimumQuantity,
                cancellationToken);

            return new InventoryOperationResult(true, EntityId: transfer.Id);
        }
        finally
        {
            if (tx != null)
            {
                await tx.DisposeAsync();
            }
        }
    }

    public async Task<InventoryOperationResult> RecordWastageAsync(
        WastageInput input,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (input.QuantityWasted <= 0m)
        {
            return new InventoryOperationResult(false, "Wasted quantity must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(input.Reason))
        {
            return new InventoryOperationResult(false, "Reason for wastage is required.");
        }

        var stock = await _context.ProjectMaterialStocks
            .FirstOrDefaultAsync(s => s.ProjectId == input.ProjectId && s.MaterialId == input.MaterialId, cancellationToken);

        var available = stock?.QuantityAvailable ?? 0m;
        if (stock == null || available < input.QuantityWasted)
        {
            return new InventoryOperationResult(
                false,
                $"Insufficient project stock. Available quantity is {available:N2}, requested wastage is {input.QuantityWasted:N2}.");
        }

        var unitPrice = stock.AverageUnitPrice;
        var lossValue = Math.Round(input.QuantityWasted * unitPrice, 2, MidpointRounding.AwayFromZero);
        var trimmedReason = input.Reason.Trim();

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (_context.Database.IsRelational())
        {
            tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var wastage = new MaterialWastage
            {
                ProjectId = input.ProjectId,
                MaterialId = input.MaterialId,
                QuantityWasted = input.QuantityWasted,
                Reason = trimmedReason,
                WastageDate = input.WastageDate.Date,
                EvidenceFilePath = input.EvidenceFilePath,
                RecordedById = actorUserId
            };

            _context.MaterialWastages.Add(wastage);
            await _context.SaveChangesAsync(cancellationToken);

            stock.QuantityAvailable -= input.QuantityWasted;

            _context.MaterialStockMovements.Add(new MaterialStockMovement
            {
                ProjectId = input.ProjectId,
                MaterialId = input.MaterialId,
                MovementType = "WASTAGE",
                Quantity = input.QuantityWasted,
                UnitPrice = unitPrice,
                TotalPrice = lossValue,
                MovementDate = input.WastageDate.Date,
                Description = trimmedReason,
                ReferenceType = "wastage",
                ReferenceId = wastage.Id,
                RecordedById = actorUserId
            });

            await _context.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            await _auditService.RecordAsync(
                actorUserId,
                "Create",
                "MaterialWastage",
                wastage.Id,
                $"Logged wastage #{wastage.Id} (Qty: {input.QuantityWasted:N2}, Loss: {lossValue:N2}) on project #{input.ProjectId}.",
                cancellationToken);

            await CheckAndNotifyLowStockAsync(
                stock.ProjectId,
                stock.MaterialId,
                stock.QuantityAvailable,
                stock.MinimumQuantity,
                cancellationToken);

            return new InventoryOperationResult(true, EntityId: wastage.Id);
        }
        finally
        {
            if (tx != null)
            {
                await tx.DisposeAsync();
            }
        }
    }

    public async Task<InventoryOperationResult> DeleteWastageAsync(
        int wastageId,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var wastage = await _context.MaterialWastages
            .FirstOrDefaultAsync(w => w.Id == wastageId, cancellationToken);
        if (wastage == null)
        {
            return new InventoryOperationResult(false, "Wastage record not found.");
        }

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        if (_context.Database.IsRelational())
        {
            tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var stock = await _context.ProjectMaterialStocks
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.ProjectId == wastage.ProjectId && s.MaterialId == wastage.MaterialId, cancellationToken);

            var unitPrice = stock?.AverageUnitPrice ?? 0m;
            var lossValue = Math.Round(wastage.QuantityWasted * unitPrice, 2, MidpointRounding.AwayFromZero);

            if (stock != null)
            {
                if (stock.IsDeleted)
                {
                    stock.IsDeleted = false;
                    stock.DeletedAt = null;
                    stock.DeletedById = null;
                }

                stock.QuantityAvailable += wastage.QuantityWasted;
            }

            _context.SoftDelete(wastage, actorUserId);

            _context.MaterialStockMovements.Add(new MaterialStockMovement
            {
                ProjectId = wastage.ProjectId,
                MaterialId = wastage.MaterialId,
                MovementType = "ADJUSTMENT",
                Quantity = wastage.QuantityWasted,
                UnitPrice = unitPrice,
                TotalPrice = lossValue,
                MovementDate = DateTime.UtcNow.Date,
                Description = $"Restored stock from reversed wastage #{wastage.Id}",
                ReferenceType = "wastage_reversal",
                ReferenceId = wastage.Id,
                RecordedById = actorUserId
            });

            await _context.SaveChangesAsync(cancellationToken);

            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            await _auditService.RecordAsync(
                actorUserId,
                "Delete",
                "MaterialWastage",
                wastage.Id,
                $"Soft-deleted wastage #{wastage.Id} and restored {wastage.QuantityWasted:N2} to project stock.",
                cancellationToken);

            return new InventoryOperationResult(true, EntityId: wastage.Id);
        }
        finally
        {
            if (tx != null)
            {
                await tx.DisposeAsync();
            }
        }
    }

    private async Task CheckAndNotifyLowStockAsync(
        int projectId,
        int materialId,
        decimal quantityAvailable,
        decimal minimumQuantity,
        CancellationToken cancellationToken)
    {
        if (_notificationService == null || quantityAvailable >= minimumQuantity)
        {
            return;
        }

        var projectName = await _context.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId)
            .Select(p => p.ProjectName)
            .FirstOrDefaultAsync(cancellationToken) ?? $"Project #{projectId}";

        var materialInfo = await _context.Materials
            .AsNoTracking()
            .Where(m => m.Id == materialId)
            .Select(m => new { m.MaterialName, m.Unit })
            .FirstOrDefaultAsync(cancellationToken);

        var materialName = materialInfo?.MaterialName ?? $"Material #{materialId}";
        var unit = materialInfo?.Unit ?? "units";
        var message = $"Low stock alert: {materialName} on {projectName} is at {quantityAvailable:N2} {unit} (minimum threshold: {minimumQuantity:N2} {unit}).";

        var admins = await _context.Users
            .AsNoTracking()
            .Where(u => u.Role == "Admin" && u.Status == "Active")
            .Select(u => new { u.Id, u.FullName, u.Email })
            .ToListAsync(cancellationToken);

        foreach (var admin in admins)
        {
            await _notificationService.NotifyAsync(
                admin.Id,
                "LowStock",
                message,
                "System",
                cancellationToken: cancellationToken);

            if (!string.IsNullOrWhiteSpace(admin.Email))
            {
                var subject = $"[SiteTrack] Low Stock Alert: {materialName} ({projectName})";
                var htmlBody = $"<p>Hello {System.Net.WebUtility.HtmlEncode(admin.FullName)},</p><p>{System.Net.WebUtility.HtmlEncode(message)}</p><p>Please review <strong>Project Stock</strong> and arrange a purchase reorder if needed.</p>";
                await _notificationService.QueueEmailNotificationAsync(
                    admin.Id,
                    "LowStock",
                    message,
                    subject,
                    admin.Email,
                    htmlBody,
                    cancellationToken);
            }
        }
    }

    private async Task<string?> ResolveSupplierNameAsync(
        int? supplierId,
        string? suppliedText,
        CancellationToken cancellationToken)
    {
        if (supplierId.HasValue && supplierId.Value > 0)
        {
            var supplierName = await _context.Suppliers
                .AsNoTracking()
                .Where(s => s.Id == supplierId.Value)
                .Select(s => s.SupplierName)
                .FirstOrDefaultAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(supplierName))
            {
                return supplierName;
            }
        }

        return string.IsNullOrWhiteSpace(suppliedText) ? null : suppliedText.Trim();
    }
}
