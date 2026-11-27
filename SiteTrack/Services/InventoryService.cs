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
}

/// <summary>
/// Atomic inventory engine handling material purchases, weighted average unit price calculation,
/// stock reversals, and stock movement ledger tracking.
/// </summary>
public class InventoryService : IInventoryService
{
    private readonly SiteTrackDbContext _context;
    private readonly IAuditService _auditService;

    public InventoryService(SiteTrackDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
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
