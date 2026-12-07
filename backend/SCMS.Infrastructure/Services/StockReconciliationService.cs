using System.Linq;
using System.Threading;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Core.Enums;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public class StockReconciliationService : IStockReconciliationService
{
    private readonly ScmsDbContext _dbContext;
    private readonly IStockLockingService _stockLocking;
    private readonly ICurrentUserService _currentUser;

    public StockReconciliationService(ScmsDbContext dbContext, IStockLockingService stockLocking, ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _stockLocking = stockLocking;
        _currentUser = currentUser;
    }

    private Guid GetActorUserId()
    {
        if (!_currentUser.IsAuthenticated)
            throw new UnauthorizedAccessException("Authenticated user identity could not be resolved.");

        return _currentUser.UserId;
    }

    private async Task<int> CalculateCurrentStockAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var movements = await _dbContext.StockMovements
            .Where(m => m.ProductId == productId)
            .ToListAsync(cancellationToken);

        int totalChange = movements.Sum(m => m.QuantityChange);
        return Math.Max(0, totalChange);
    }

    public async Task<IEnumerable<StockReconciliationDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var reconciliations = await _dbContext.StockReconciliations
            .Include(r => r.CountedByUser)
            .Include(r => r.StockReconciliationItems)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return reconciliations.Select(rl => new StockReconciliationDto
        {
            ReconciliationId = rl.ReconciliationId,
            CountedBy = rl.CountedBy,
            CountedByName = rl.CountedByUser?.FullName ?? string.Empty,
            ReconciliationDate = rl.ReconciliationDate,
            Status = rl.Status.ToString(),
            Notes = rl.Notes,
            Items = rl.StockReconciliationItems.Select(ri => new StockReconciliationItemDto
            {
                ReconciliationItemId = ri.ReconciliationItemId,
                ProductId = ri.ProductId,
                ProductName = ri.Product?.ProductName ?? string.Empty,
                SystemQuantity = ri.SystemQuantity,
                PhysicalQuantity = ri.PhysicalQuantity,
                DifferenceQuantity = ri.DifferenceQuantity,
                Notes = ri.Notes
            }).ToList(),
            CreatedAt = rl.CreatedAt,
            CompletedAt = rl.CompletedAt
        }).ToList();
    }

    public async Task<StockReconciliationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var reconciliation = await _dbContext.StockReconciliations
            .Include(r => r.CountedByUser)
            .Include(r => r.StockReconciliationItems)
            .FirstOrDefaultAsync(r => r.ReconciliationId == id, cancellationToken);

        if (reconciliation is null)
            return null;

        return new StockReconciliationDto
        {
            ReconciliationId = reconciliation.ReconciliationId,
            CountedBy = reconciliation.CountedBy,
            CountedByName = reconciliation.CountedByUser?.FullName ?? string.Empty,
            ReconciliationDate = reconciliation.ReconciliationDate,
            Status = reconciliation.Status.ToString(),
            Notes = reconciliation.Notes,
            Items = reconciliation.StockReconciliationItems.Select(ri => new StockReconciliationItemDto
            {
                ReconciliationItemId = ri.ReconciliationItemId,
                ProductId = ri.ProductId,
                ProductName = ri.Product?.ProductName ?? string.Empty,
                SystemQuantity = ri.SystemQuantity,
                PhysicalQuantity = ri.PhysicalQuantity,
                DifferenceQuantity = ri.DifferenceQuantity,
                Notes = ri.Notes
            }).ToList(),
            CreatedAt = reconciliation.CreatedAt,
            CompletedAt = reconciliation.CompletedAt
        };
    }

    public async Task<StockReconciliationDto> CreateAsync(CreateStockReconciliationRequest request, CancellationToken cancellationToken = default)
    {
        var reconciliation = new StockReconciliation
        {
            ReconciliationId = Guid.NewGuid(),
            CountedBy = GetActorUserId(),
            ReconciliationDate = request.ReconciliationDate,
            Status = StockReconciliationStatus.Draft,
            Notes = request.Notes,
            StockReconciliationItems = new List<StockReconciliationItem>()
        };

        foreach (var item in request.Items)
        {
            var product = await _dbContext.Products.FindAsync(new object[] { item.ProductId }, cancellationToken);
            if (product is null)
                throw new KeyNotFoundException($"Product {item.ProductId} not found");

            // Do not trust client-submitted system quantities; calculate server-side.
            int systemQuantity = await CalculateCurrentStockAsync(item.ProductId, cancellationToken);

            var reconciliationItem = new StockReconciliationItem
            {
                ReconciliationItemId = Guid.NewGuid(),
                ReconciliationId = reconciliation.ReconciliationId,
                ProductId = item.ProductId,
                SystemQuantity = systemQuantity,
                PhysicalQuantity = item.PhysicalQuantity,
                DifferenceQuantity = item.PhysicalQuantity - systemQuantity,
                Notes = item.Notes
            };

            _dbContext.StockReconciliationItems.Add(reconciliationItem);
            reconciliation.StockReconciliationItems.Add(reconciliationItem);
        }

        _dbContext.StockReconciliations.Add(reconciliation);

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "StockReconciliationCreated",
            EntityName = "StockReconciliation",
            EntityId = reconciliation.ReconciliationId,
            NewValues = $"Reconciliation for {reconciliation.StockReconciliationItems.Count} items",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(reconciliation.ReconciliationId, cancellationToken);
    }

    public async Task<StockReconciliationDto> PostAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var reconciliation = await _dbContext.StockReconciliations
            .Include(r => r.StockReconciliationItems)
            .FirstOrDefaultAsync(r => r.ReconciliationId == id, cancellationToken);

        if (reconciliation is null)
            throw new KeyNotFoundException($"Stock Reconciliation {id} not found");

        if (reconciliation.Status == StockReconciliationStatus.Completed)
            throw new InvalidOperationException("This reconciliation has already been posted and cannot be modified.");

        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var productIds = reconciliation.StockReconciliationItems
                .Select(ri => ri.ProductId)
                .Distinct()
                .OrderBy(pid => pid)
                .ToList();

            foreach (var pid in productIds)
            {
                await _stockLocking.LockProductAsync(pid, cancellationToken);
            }

            foreach (var item in reconciliation.StockReconciliationItems)
            {
                int currentStock = await CalculateCurrentStockAsync(item.ProductId, cancellationToken);

                int difference = item.PhysicalQuantity - currentStock;

                item.SystemQuantity = currentStock;
                item.DifferenceQuantity = difference;

                if (difference != 0)
                {
                    if (difference < 0)
                    {
                        int availableStock = currentStock;
                        if (availableStock + difference < 0)
                        {
                            await transaction.RollbackAsync(cancellationToken);
                            throw new InvalidOperationException(
                                $"Insufficient stock for product {item.ProductId}. " +
                                $"Current stock: {availableStock}, Required decrease: {Math.Abs(difference)}");
                        }
                    }

                    var movement = new StockMovement
                    {
                        StockMovementId = Guid.NewGuid(),
                        ProductId = item.ProductId,
                        MovementType = difference > 0 ? "StockAdjustment" : "InventoryAdjustment",
                        QuantityChange = difference,
                        ReferenceType = "StockReconciliation",
                        ReferenceId = reconciliation.ReconciliationId,
                        Reason = "Stock reconciliation: physical count vs system stock",
                        RecordedBy = GetActorUserId(),
                        CreatedAt = DateTime.UtcNow
                    };

                    _dbContext.StockMovements.Add(movement);
                }
            }

            reconciliation.Status = StockReconciliationStatus.Completed;
            reconciliation.CompletedAt = DateTime.UtcNow;

            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "StockReconciliationPosted",
                EntityName = "StockReconciliation",
                EntityId = reconciliation.ReconciliationId,
                NewValues = $"Reconciliation posted",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            try { await transaction.RollbackAsync(cancellationToken); } catch { }
            throw;
        }

        return await GetByIdAsync(reconciliation.ReconciliationId, cancellationToken);
    }
}