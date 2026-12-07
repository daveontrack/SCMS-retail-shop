using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public class StockLockingService : IStockLockingService
{
    private readonly ScmsDbContext _dbContext;

    public StockLockingService(ScmsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Acquires a PostgreSQL SELECT FOR UPDATE lock on a product row within an active transaction.
    /// The lock is held until the transaction is committed or rolled back.
    /// Other transactions must wait for this lock to be released.
    /// </summary>
    public async Task LockProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.ExecuteSqlRawAsync(
            "SELECT 1 FROM \"Products\" WHERE \"ProductId\" = {0} FOR UPDATE",
            new object[] { productId },
            cancellationToken);
    }

    /// <summary>
    /// Calculates the current available stock for a product by summing all StockMovement QuantityChanges.
    /// Stock starts at 0 and movements accumulate (positive = incoming, negative = outgoing).
    /// This method must be called within a transaction that holds product locks.
    /// </summary>
    public async Task<int> CalculateCurrentStockAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var movements = await _dbContext.StockMovements
            .Where(m => m.ProductId == productId)
            .ToListAsync(cancellationToken);

        int totalChange = movements.Sum(m => m.QuantityChange);
        // Current stock = sum of all quantity changes (positive = incoming, negative = outgoing)
        // Products start with 0 and movements accumulate
        return Math.Max(0, totalChange);
    }

    /// <summary>
    /// Creates a StockMovement record for the given product with the specified quantity change.
    /// Must be called after locking the product row within a transaction.
    /// </summary>
    public async Task CreateStockMovementAsync(Guid productId, string movementType, int quantityChange, Guid? referenceId, string reason, Guid recordedBy)
    {
        var movement = new StockMovement
        {
            StockMovementId = Guid.NewGuid(),
            ProductId = productId,
            MovementType = movementType,
            QuantityChange = quantityChange,
            ReferenceId = referenceId,
            Reason = reason,
            RecordedBy = recordedBy,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.StockMovements.Add(movement);
        await _dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Checks whether the given quantity is available for the product.
    /// Locks the product row and validates stock availability.
    /// Returns false if insufficient stock, true if sufficient stock.
    /// </summary>
    public async Task<bool> TryEnsureStockAvailableAsync(Guid productId, int quantity, CancellationToken cancellationToken = default)
    {
        // Lock the product row using FOR UPDATE
        await LockProductAsync(productId, cancellationToken);

        var currentStock = await CalculateCurrentStockAsync(productId, cancellationToken);
        if (currentStock < quantity)
            return false;

        return true;
    }
}