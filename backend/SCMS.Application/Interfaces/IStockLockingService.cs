using System.Threading;
using System.Threading.Tasks;
using SCMS.Core.Entities;

namespace SCMS.Application.Interfaces;

/// <summary>
/// Shared stock-locking abstraction for all stock-changing operations.
/// Ensures consistent PostgreSQL SELECT FOR UPDATE row locking across:
/// - Sales reservations and releases
/// - Purchase receiving
/// - Inventory adjustments
/// - Stock reconciliation posting
///
/// Lock ordering: always acquire locks in ascending ProductId order
/// to prevent deadlocks when multiple products are involved.
/// </summary>
public interface IStockLockingService
{
    /// <summary>
    /// Acquires a PostgreSQL SELECT FOR UPDATE lock on a product row within an active transaction.
    /// The lock is held until the transaction is committed or rolled back.
    /// Other transactions must wait for this lock to be released.
    /// </summary>
    Task LockProductAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Calculates the current available stock for a product by summing all StockMovement QuantityChanges.
    /// Stock starts at 0 and movements accumulate (positive = incoming, negative = outgoing).
    /// This method must be called within a transaction that holds product locks.
    /// </summary>
    Task<int> CalculateCurrentStockAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a StockMovement record for the given product with the specified quantity change.
    /// Must be called after locking the product row.
    /// </summary>
    Task CreateStockMovementAsync(Guid productId, string movementType, int quantityChange, Guid? referenceId, string reason, Guid recordedBy);

    /// <summary>
    /// Checks whether the given quantity is available for the product.
    /// Locks the product row and validates stock availability.
    /// Returns false if insufficient stock, true if sufficient stock.
    /// </summary>
    Task<bool> TryEnsureStockAvailableAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
}