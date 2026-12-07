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

public class InventoryService : IInventoryService
{
    private readonly ScmsDbContext _dbContext;
    private readonly IStockLockingService _stockLocking;
    private readonly ICurrentUserService _currentUser;

    public InventoryService(ScmsDbContext dbContext, IStockLockingService stockLocking, ICurrentUserService currentUser)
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

    public async Task<IEnumerable<StockMovementDto>> GetStockMovementsAsync(
        Guid? productId = null,
        string? movementType = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StockMovements.AsQueryable();

        if (productId.HasValue)
            query = query.Where(m => m.ProductId == productId.Value);

        if (!string.IsNullOrEmpty(movementType))
            query = query.Where(m => m.MovementType == movementType);

        var movements = await query
            .Include(m => m.Product)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

        return movements.Select(m => new StockMovementDto
        {
            StockMovementId = m.StockMovementId,
            ProductId = m.ProductId,
            ProductName = m.Product?.ProductName ?? string.Empty,
            MovementType = m.MovementType,
            QuantityChange = m.QuantityChange,
            ReferenceType = m.ReferenceType,
            ReferenceId = m.ReferenceId,
            RecordedBy = m.RecordedBy,
            RecordedByName = m.RecordedByUser?.FullName ?? string.Empty,
            Reason = m.Reason,
            CreatedAt = m.CreatedAt
        }).ToList();
    }

    public async Task<StockLevelDto> GetCurrentStockAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        await _stockLocking.LockProductAsync(productId, cancellationToken);

        var currentStock = await CalculateCurrentStockAsync(productId, cancellationToken);
        var product = await _dbContext.Products.FindAsync(new object[] { productId }, cancellationToken);

        return new StockLevelDto
        {
            ProductId = productId,
            ProductName = product?.ProductName ?? string.Empty,
            Sku = product?.Sku ?? string.Empty,
            CategoryName = product?.Category?.CategoryName ?? string.Empty,
            CurrentStock = currentStock,
            ReorderLevel = product?.ReorderLevel ?? 0,
            IsLowStock = currentStock <= (product?.ReorderLevel ?? 0)
        };
    }

    public async Task<AdjustmentResultDto> RecordAdjustmentAsync(
        Guid productId,
        int quantityChange,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (quantityChange == 0)
            return new AdjustmentResultDto
            {
                Success = false,
                ErrorMessage = "Quantity change must be non-zero"
            };

        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await _stockLocking.LockProductAsync(productId, cancellationToken);

            var currentStock = await CalculateCurrentStockAsync(productId, cancellationToken);
            if (currentStock + quantityChange < 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new AdjustmentResultDto
                {
                    Success = false,
                    ErrorMessage = $"Insufficient stock. Current stock: {currentStock}, Decrease: {Math.Abs(quantityChange)}"
                };
            }

            var movement = new StockMovement
            {
                StockMovementId = Guid.NewGuid(),
                ProductId = productId,
                MovementType = "InventoryAdjustment",
                QuantityChange = quantityChange,
                ReferenceType = "InventoryAdjustment",
                ReferenceId = null,
                Reason = reason,
                RecordedBy = GetActorUserId(),
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.StockMovements.Add(movement);

            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "InventoryAdjusted",
                EntityName = "StockMovement",
                EntityId = movement.StockMovementId,
                NewValues = $"ProductId: {productId}, Change: {quantityChange}, Reason: {reason}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var newStock = await CalculateCurrentStockAsync(productId, cancellationToken);
            var product = await _dbContext.Products.FindAsync(new object[] { productId }, cancellationToken);

            return new AdjustmentResultDto
            {
                Success = true,
                NewStock = newStock,
                ProductName = product?.ProductName ?? string.Empty,
                Message = $"Stock adjustment recorded: {(quantityChange > 0 ? "increase" : "decrease")} of {Math.Abs(quantityChange)} units"
            };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}