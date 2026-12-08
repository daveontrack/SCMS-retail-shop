using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Enums;
using SCMS.Core.Entities;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public class SaleService : ISaleService
{
    private readonly ScmsDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ILoyaltyDiscountService _loyaltyDiscountService;

    public SaleService(ScmsDbContext dbContext, ICurrentUserService currentUser, ILoyaltyDiscountService loyaltyDiscountService)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _loyaltyDiscountService = loyaltyDiscountService;
    }

    /// <summary>
    /// Begins a database transaction for atomic operations.
    /// All entity changes within the returned transaction scope will be committed or rolled back together.
    /// </summary>
    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Database.BeginTransactionAsync(isolationLevel: IsolationLevel.ReadCommitted, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Gets the authenticated actor user ID from the JWT claims.
    /// Never uses Guid.Empty for normal authenticated operations, never generates random IDs.
    /// </summary>
    private Guid GetActorUserId()
    {
        if (!_currentUser.IsAuthenticated)
            throw new UnauthorizedAccessException("Authenticated user identity could not be resolved.");

        return _currentUser.UserId;
    }

    /// <summary>
    /// Calculates the available stock for a product by summing all StockMovement QuantityChanges.
    /// Stock starts at 0 and movements accumulate (positive = incoming, negative = outgoing).
    /// </summary>
    private async Task<int> CalculateCurrentStockAsync(Guid productId, IDbContextTransaction transaction, CancellationToken cancellationToken = default)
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
    /// Checks whether the given quantity is available for the product within the transaction.
    /// Locks the product row using FOR UPDATE to prevent concurrent modifications.
    /// </summary>
    private async Task<bool> TryReserveStockAsync(Guid productId, int quantity, IDbContextTransaction transaction, CancellationToken cancellationToken = default)
    {
        // Lock the product row to prevent concurrent stock reservations.
        // This uses PostgreSQL FOR UPDATE to acquire a row-level lock within the transaction.
        await _dbContext.Database.ExecuteSqlRawAsync(
            "SELECT 1 FROM \"Products\" WHERE \"ProductId\" = {0} FOR UPDATE",
            new object[] { productId },
            cancellationToken);

        var currentStock = await CalculateCurrentStockAsync(productId, transaction, cancellationToken);
        if (currentStock < quantity)
            return false;

        // Create a negative StockMovement to reserve the stock (outgoing)
        var reservationMovement = new StockMovement
        {
            StockMovementId = Guid.NewGuid(),
            ProductId = productId,
            MovementType = "SaleReservation",
            QuantityChange = -quantity,
            ReferenceId = null,
            Reason = "Sale item reservation",
            RecordedBy = GetActorUserId(),
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.StockMovements.Add(reservationMovement);
        return true;
    }

    /// <summary>
    /// Releases a previously reserved stock quantity by creating a positive StockMovement.
    /// </summary>
    private async Task ReleaseStockReservationAsync(Guid productId, int quantity, IDbContextTransaction transaction, CancellationToken cancellationToken = default)
    {
        // Lock the product row
        await _dbContext.Database.ExecuteSqlRawAsync(
            "SELECT 1 FROM \"Products\" WHERE \"ProductId\" = {0} FOR UPDATE",
            new object[] { productId },
            cancellationToken);

        // Create a positive StockMovement to release the reservation (incoming)
        var releaseMovement = new StockMovement
        {
            StockMovementId = Guid.NewGuid(),
            ProductId = productId,
            MovementType = "SaleReservationRelease",
            QuantityChange = quantity,
            ReferenceId = null,
            Reason = "Sale item removal/reservation release",
            RecordedBy = GetActorUserId(),
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.StockMovements.Add(releaseMovement);
    }

    /// <summary>
    /// Creates a stock reversal movement to reverse a previous reservation.
    /// </summary>
    private async Task CreateStockReversalAsync(Guid productId, int quantity, IDbContextTransaction transaction, string movementType, Guid? referenceId, string reason, CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.ExecuteSqlRawAsync(
            "SELECT 1 FROM \"Products\" WHERE \"ProductId\" = {0} FOR UPDATE",
            new object[] { productId },
            cancellationToken);

        var reversalMovement = new StockMovement
        {
            StockMovementId = Guid.NewGuid(),
            ProductId = productId,
            MovementType = movementType,
            QuantityChange = quantity, // Positive = restoring stock
            ReferenceId = referenceId,
            Reason = reason,
            RecordedBy = GetActorUserId(),
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.StockMovements.Add(reversalMovement);
    }

    public async Task<IEnumerable<SaleDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var sales = await _dbContext.Sales
            .Select(s => new SaleDto
            {
                SaleId = s.SaleId,
                SaleNumber = s.SaleNumber,
                CustomerId = s.CustomerId,
                CustomerName = s.Customer != null ? s.Customer.FullName : string.Empty,
                CashierId = s.CashierId,
                CashierName = s.Cashier.FullName,
                LoyaltyDiscountId = s.LoyaltyDiscountId,
                SaleStatus = s.SaleStatus.ToString(),
                Subtotal = s.Subtotal,
                DiscountAmount = s.DiscountAmount,
                TotalAmount = s.TotalAmount,
                CreatedAt = s.CreatedAt,
                CompletedAt = s.CompletedAt,
                CancelledAt = s.CancelledAt,
                CancellationReason = s.CancellationReason
            })
            .ToListAsync(cancellationToken);

        return sales;
    }

    public async Task<SaleDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Read operation - no transaction needed, but we return tracked entity data
        var sale = await _dbContext.Sales
            .Include(s => s.SaleItems)
            .ThenInclude(si => si.Product)
            .Include(s => s.Payments)
            .Include(s => s.Customer)
            .Include(s => s.Cashier)
            .FirstOrDefaultAsync(s => s.SaleId == id, cancellationToken);

        if (sale is null)
            return null;

        return new SaleDto
        {
            SaleId = sale.SaleId,
            SaleNumber = sale.SaleNumber,
            CustomerId = sale.CustomerId,
            CustomerName = sale.Customer?.FullName,
            CashierId = sale.CashierId,
            CashierName = sale.Cashier?.FullName,
            LoyaltyDiscountId = sale.LoyaltyDiscountId,
            SaleStatus = sale.SaleStatus.ToString(),
            Subtotal = sale.Subtotal,
            DiscountAmount = sale.DiscountAmount,
            TotalAmount = sale.TotalAmount,
            CreatedAt = sale.CreatedAt,
            CompletedAt = sale.CompletedAt,
            CancelledAt = sale.CancelledAt,
            CancellationReason = sale.CancellationReason,
            Items = sale.SaleItems.Select(item => new SaleItemDto
            {
                SaleItemId = item.SaleItemId,
                ProductId = item.ProductId,
                ProductName = item.Product?.ProductName,
                Sku = item.Product?.Sku,
                Unit = item.Product?.Unit,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineTotal,
                CreatedAt = item.CreatedAt
            }).ToList(),
            Payments = sale.Payments.Select(p => new PaymentDto
            {
                PaymentId = p.PaymentId,
                PaymentMethod = p.PaymentMethod == Core.Enums.PaymentMethod.BankTransfer ? "Bank Transfer" : p.PaymentMethod.ToString(),
                Amount = p.Amount,
                PaymentStatus = p.PaymentStatus.ToString(),
                ReferenceNumber = p.ReferenceNumber,
                PaidAt = p.PaidAt,
                RecordedBy = p.RecordedBy,
                RecordedByName = p.RecordedByUser?.FullName,
                Notes = p.Notes
            }).ToList()
        };
    }

    public async Task<SaleDto> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken = default)
    {
        using var transaction = await BeginTransactionAsync(cancellationToken);

        try
        {
            // Create the sale with CashierId from authenticated user
            var sale = new Sale
            {
                SaleId = Guid.NewGuid(),
                SaleNumber = Guid.NewGuid().ToString("N").Substring(0, 12),
                CustomerId = request.CustomerId,
                CashierId = GetActorUserId(), // Populated from authenticated user, not random Guid
                SaleStatus = SaleStatus.Draft,
                Subtotal = 0,
                DiscountAmount = 0,
                TotalAmount = 0,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.Sales.Add(sale);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Add sale items with stock reservation
            foreach (var itemRequest in request.Items)
            {
                // Lock the product row for update to prevent concurrent reservations
                await _dbContext.Database.ExecuteSqlRawAsync(
                    "SELECT 1 FROM \"Products\" WHERE \"ProductId\" = {0} FOR UPDATE",
                    new object[] { itemRequest.ProductId },
                    cancellationToken);

                var product = await _dbContext.Products.FindAsync(new object[] { itemRequest.ProductId }, cancellationToken);
                if (product is null)
                    throw new KeyNotFoundException($"Product {itemRequest.ProductId} not found");

                if (!product.IsActive)
                    throw new InvalidOperationException($"Product {itemRequest.ProductId} is inactive");

                // Calculate available stock (locked within transaction)
                var currentStock = await CalculateCurrentStockAsync(itemRequest.ProductId, transaction, cancellationToken);
                if (currentStock < itemRequest.Quantity)
                    throw new InvalidOperationException($"Insufficient stock for product {itemRequest.ProductId}. Available: {currentStock}, Requested: {itemRequest.Quantity}");

                // Validate price
                var unitPrice = itemRequest.UnitPrice;
                if (unitPrice <= 0)
                    unitPrice = product.SellingPrice;

                var lineTotal = unitPrice * itemRequest.Quantity;

                // Create StockMovement for stock reservation (negative = outgoing)
                var reservationMovement = new StockMovement
                {
                    StockMovementId = Guid.NewGuid(),
                    ProductId = itemRequest.ProductId,
                    MovementType = "SaleReservation",
                    QuantityChange = -itemRequest.Quantity,
                    ReferenceId = sale.SaleId,
                    Reason = "Sale item reservation",
                    RecordedBy = GetActorUserId(),
                    CreatedAt = DateTime.UtcNow
                };

                _dbContext.StockMovements.Add(reservationMovement);

                var saleItem = new SaleItem
                {
                    SaleItemId = Guid.NewGuid(),
                    SaleId = sale.SaleId,
                    ProductId = itemRequest.ProductId,
                    Quantity = itemRequest.Quantity,
                    UnitPrice = unitPrice,
                    LineTotal = lineTotal,
                    CreatedAt = DateTime.UtcNow
                };

                _dbContext.SaleItems.Add(saleItem);
            }

            // Single commit: save all changes (sale, items, reservations) atomically
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Emit audit log within the same transaction
            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "SaleCreated",
                EntityName = "Sale",
                EntityId = sale.SaleId,
                OldValues = null,
                NewValues = $"SaleNumber: {sale.SaleNumber}, Items: {request.Items.Count}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(sale.SaleId, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<SaleDto> AddSaleItemAsync(Guid saleId, CreateSaleItemRequest request, CancellationToken cancellationToken = default)
    {
        using var transaction = await BeginTransactionAsync(cancellationToken);

        try
        {
            var sale = await _dbContext.Sales.FindAsync(new object[] { saleId }, cancellationToken);
            if (sale is null)
                throw new KeyNotFoundException($"Sale {saleId} not found");

            if (sale.SaleStatus != SaleStatus.Draft)
                throw new InvalidOperationException("Only draft sales can have items added");

            // Lock the product row for update to prevent concurrent reservations
            await _dbContext.Database.ExecuteSqlRawAsync(
                "SELECT 1 FROM \"Products\" WHERE \"ProductId\" = {0} FOR UPDATE",
                new object[] { request.ProductId },
                cancellationToken);

            var product = await _dbContext.Products.FindAsync(new object[] { request.ProductId }, cancellationToken);
            if (product is null)
                throw new KeyNotFoundException($"Product {request.ProductId} not found");

            if (!product.IsActive)
                throw new InvalidOperationException($"Product {request.ProductId} is inactive");

            // Calculate available stock within the transaction (locked)
            var currentStock = await CalculateCurrentStockAsync(request.ProductId, transaction, cancellationToken);
            if (currentStock < request.Quantity)
                throw new InvalidOperationException($"Insufficient stock for product {request.ProductId}. Available: {currentStock}, Requested: {request.Quantity}");

            // Validate price
            var unitPrice = request.UnitPrice;
            if (unitPrice <= 0)
                unitPrice = product.SellingPrice;

            var lineTotal = unitPrice * request.Quantity;

            // Create StockMovement for stock reservation
            var reservationMovement = new StockMovement
            {
                StockMovementId = Guid.NewGuid(),
                ProductId = request.ProductId,
                MovementType = "SaleReservation",
                QuantityChange = -request.Quantity,
                ReferenceId = saleId,
                Reason = "Sale item reservation",
                RecordedBy = GetActorUserId(),
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.StockMovements.Add(reservationMovement);

            var saleItem = new SaleItem
            {
                SaleItemId = Guid.NewGuid(),
                SaleId = saleId,
                ProductId = request.ProductId,
                Quantity = request.Quantity,
                UnitPrice = unitPrice,
                LineTotal = lineTotal,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.SaleItems.Add(saleItem);

            // Single commit: save item + reservation atomically
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Audit log
            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "SaleItemAdded",
                EntityName = "SaleItem",
                EntityId = saleItem.SaleItemId,
                OldValues = null,
                NewValues = $"Product: {product.ProductName}, Quantity: {request.Quantity}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(saleId, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<SaleDto> RemoveSaleItemAsync(Guid saleId, RemoveSaleItemRequest request, CancellationToken cancellationToken = default)
    {
        using var transaction = await BeginTransactionAsync(cancellationToken);

        try
        {
            var saleItem = await _dbContext.SaleItems
                .FirstOrDefaultAsync(x => x.SaleId == saleId && x.SaleItemId == request.SaleItemId, cancellationToken);

            if (saleItem is null)
                throw new KeyNotFoundException($"Sale item {request.SaleItemId} not found in sale {saleId}");

            var sale = await _dbContext.Sales.FindAsync(new object[] { saleId }, cancellationToken);
            if (sale is null)
                throw new KeyNotFoundException($"Sale {saleId} not found");

            if (sale.SaleStatus != SaleStatus.Draft)
                throw new InvalidOperationException("Only draft sales can have items removed");

            var product = await _dbContext.Products.FindAsync(new object[] { saleItem.ProductId }, cancellationToken);
            if (product is null)
                throw new KeyNotFoundException($"Product {saleItem.ProductId} not found");

            // Restore stock by creating a positive StockMovement to offset the original reservation
            // Lock the product row
            await _dbContext.Database.ExecuteSqlRawAsync(
                "SELECT 1 FROM \"Products\" WHERE \"ProductId\" = {0} FOR UPDATE",
                new object[] { saleItem.ProductId },
                cancellationToken);

            var releaseMovement = new StockMovement
            {
                StockMovementId = Guid.NewGuid(),
                ProductId = saleItem.ProductId,
                MovementType = "SaleItemRemoval",
                QuantityChange = saleItem.Quantity, // Positive = restoring stock
                ReferenceId = sale.SaleId,
                Reason = "Sale item removal - stock restoration",
                RecordedBy = GetActorUserId(),
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.StockMovements.Add(releaseMovement);

            _dbContext.SaleItems.Remove(saleItem);

            // Single commit: remove item + add reversal movement atomically
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Audit log
            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "SaleItemRemoved",
                EntityName = "SaleItem",
                EntityId = saleItem.SaleItemId,
                OldValues = $"Quantity: {saleItem.Quantity}",
                NewValues = null,
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(saleId, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<SaleDto> CompleteSaleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var transaction = await BeginTransactionAsync(cancellationToken);

        try
        {
            var sale = await _dbContext.Sales
                .Include(s => s.SaleItems)
                .Include(s => s.Payments)
                .FirstOrDefaultAsync(s => s.SaleId == id, cancellationToken);

            if (sale is null)
                throw new KeyNotFoundException($"Sale {id} not found");

            // Prevent duplicate completion: only Draft sales can be completed
            if (sale.SaleStatus != SaleStatus.Draft)
            {
                if (sale.SaleStatus == SaleStatus.Completed)
                    throw new InvalidOperationException("This sale has already been completed");
                if (sale.SaleStatus == SaleStatus.Cancelled)
                    throw new InvalidOperationException("Cannot complete a cancelled sale");
                throw new InvalidOperationException("Invalid sale status for completion");
            }

            // Prevent empty sales from being completed
            if (sale.SaleItems.Count == 0)
                throw new InvalidOperationException("Cannot complete an empty sale. Add at least one item before completing.");

            // Calculate subtotal, discount, and total
            sale.Subtotal = sale.SaleItems.Sum(item => item.LineTotal);

            // Check for eligible loyalty discount using the sale's actual customer ID.
            // Guid.Empty represents an anonymous sale only when CustomerId is null.
            var customerId = sale.CustomerId ?? Guid.Empty;
            var validDiscounts = await _loyaltyDiscountService.GetValidForSaleAsync(
                customerId,
                sale.Subtotal,
                cancellationToken: cancellationToken);

            // Calculate the authoritative discount amount for each eligible discount.
            // Discounts are not stacked; the best deterministic discount is selected.
            var discountCandidates = validDiscounts
                .Select(discount => new
                {
                    Discount = discount,
                    Amount = discount.DiscountType == nameof(DiscountType.Percentage)
                        ? Math.Min(sale.Subtotal, sale.Subtotal * discount.DiscountValue / 100m)
                        : Math.Min(sale.Subtotal, discount.DiscountValue)
                })
                .Where(x => x.Amount > 0m && x.Amount <= sale.Subtotal)
                .OrderByDescending(x => x.Amount)
                .ThenByDescending(x => x.Discount.CustomerId.HasValue)
                .ThenByDescending(x => x.Discount.MinimumPurchase)
                .ThenBy(x => x.Discount.DiscountId)
                .ToList();

            if (discountCandidates.Any())
            {
                var selectedDiscount = discountCandidates.First();
                sale.LoyaltyDiscountId = selectedDiscount.Discount.DiscountId;
                sale.DiscountAmount = selectedDiscount.Amount;
                sale.TotalAmount = sale.Subtotal - sale.DiscountAmount;
            }
            else
            {
                sale.LoyaltyDiscountId = null;
                sale.DiscountAmount = 0;
                sale.TotalAmount = sale.Subtotal;
            }

            if (sale.DiscountAmount < 0 || sale.DiscountAmount > sale.Subtotal || sale.TotalAmount < 0)
                throw new InvalidOperationException("Invalid discount calculation");

            // Validate persisted payments before completing the sale.
            var totalPaid = sale.Payments.Sum(p => p.Amount);
            if (!sale.Payments.Any() || totalPaid < sale.TotalAmount)
                throw new InvalidOperationException("Cannot complete sale: insufficient payment recorded.");

            sale.SaleStatus = SaleStatus.Completed;
            sale.CompletedAt = DateTime.UtcNow;

            // Stock reservations were already created when items were added to the draft sale.
            // No additional movements needed - the existing reservations are now committed.

            // Single commit: update sale status atomically
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Audit log
            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "SaleCompleted",
                EntityName = "Sale",
                EntityId = sale.SaleId,
                OldValues = "Status: Draft",
                NewValues = $"Status: {SaleStatus.Completed}, Subtotal: {sale.Subtotal:F2}, Discount: {sale.DiscountAmount:F2}, Total: {sale.TotalAmount:F2}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<SaleDto> CancelSaleAsync(Guid id, CancelSaleRequest request, CancellationToken cancellationToken = default)
    {
        using var transaction = await BeginTransactionAsync(cancellationToken);

        try
        {
            var sale = await _dbContext.Sales
                .Include(s => s.SaleItems)
                .FirstOrDefaultAsync(s => s.SaleId == id, cancellationToken);

            if (sale is null)
                throw new KeyNotFoundException($"Sale {id} not found");

            // Check valid cancellation transitions: Draft or Completed sales can be cancelled
            if (sale.SaleStatus != SaleStatus.Draft && sale.SaleStatus != SaleStatus.Completed)
            {
                throw new InvalidOperationException("Only draft or completed sales can be cancelled");
            }

            // Prevent duplicate cancellation:
            // If already cancelled, return conflict
            if (sale.SaleStatus == SaleStatus.Cancelled)
            {
                throw new InvalidOperationException("This sale has already been cancelled. No stock reversal will be performed.");
            }

            // Reverse stock movements for sale items
            // Create positive StockMovements to offset the original negative reservations
            foreach (var item in sale.SaleItems)
            {
                // Lock the product row
                await _dbContext.Database.ExecuteSqlRawAsync(
                    "SELECT 1 FROM \"Products\" WHERE \"ProductId\" = {0} FOR UPDATE",
                    new object[] { item.ProductId },
                    cancellationToken);

                // Check if a cancellation movement already exists for this item/product combination
                // to prevent double reversal. We check by looking for existing SaleCancellation movements.
                bool cancellationAlreadyExists = await _dbContext.StockMovements
                    .AnyAsync(m =>
                        m.ProductId == item.ProductId &&
                        m.MovementType == "SaleCancellation" &&
                        m.QuantityChange > 0 && // Positive = restoration
                        m.ReferenceId == sale.SaleId &&
                        m.RecordedBy == GetActorUserId(),
                        cancellationToken: cancellationToken);

                if (cancellationAlreadyExists)
                    throw new InvalidOperationException("Cancellation stock reversal has already been performed for this sale. No double reversal will be applied.");

                var cancellationMovement = new StockMovement
                {
                    StockMovementId = Guid.NewGuid(),
                    ProductId = item.ProductId,
                    MovementType = "SaleCancellation",
                    QuantityChange = item.Quantity, // Positive = restoring stock to available
                    ReferenceId = sale.SaleId,
                    Reason = request?.Reason ?? "Sale cancellation",
                    RecordedBy = GetActorUserId(),
                    CreatedAt = DateTime.UtcNow
                };

                _dbContext.StockMovements.Add(cancellationMovement);
            }

            // Update sale status
            sale.SaleStatus = SaleStatus.Cancelled;
            sale.CancelledAt = DateTime.UtcNow;
            sale.CancellationReason = request?.Reason;

            // Single commit: update sale status + add reversal movements atomically
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Audit log
            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "SaleCancelled",
                EntityName = "Sale",
                EntityId = sale.SaleId,
                OldValues = $"Status: {sale.SaleStatus}",
                NewValues = $"Status: {SaleStatus.Cancelled}, Reason: {request?.Reason}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<SaleDto> RecordPaymentAsync(Guid id, CreatePaymentRequest request, CancellationToken cancellationToken = default)
    {
        using var transaction = await BeginTransactionAsync(cancellationToken);

        try
        {
            var sale = await _dbContext.Sales
                .Include(s => s.Payments)
                .FirstOrDefaultAsync(s => s.SaleId == id, cancellationToken);

            if (sale is null)
                throw new KeyNotFoundException($"Sale {id} not found");

            // Reject payment on cancelled sale
            if (sale.SaleStatus == SaleStatus.Cancelled)
                throw new InvalidOperationException("Cannot record payment on a cancelled sale");

            // Reject zero or negative payment amounts
            if (request.Amount <= 0)
                throw new InvalidOperationException("Payment amount must be greater than zero");

            // Normalize and validate payment method against enum
            var normalizedPaymentMethod = request.PaymentMethod == "Bank Transfer"
                ? "BankTransfer"
                : request.PaymentMethod;

            if (!System.Enum.IsDefined(typeof(Core.Enums.PaymentMethod), normalizedPaymentMethod))
                throw new InvalidOperationException($"Unsupported payment method: {request.PaymentMethod}");

            // Validate payment amount against outstanding balance
            // TotalAmount represents the sale's financial total (subtotal - discount)
            // Payments are recorded separately; we track the running total
            var existingPaymentsTotal = sale.Payments.Sum(p => p.Amount);
            var newPaymentAmount = request.Amount;
            var runningTotal = existingPaymentsTotal + newPaymentAmount;

            // Check for overpayment
            // Business rule: overpayments are allowed but the excess is noted
            // The sale TotalAmount remains the owed amount, not the cumulative payments
            bool isOverPayment = runningTotal > sale.TotalAmount;

            var payment = new Payment
            {
                PaymentId = Guid.NewGuid(),
                SaleId = sale.SaleId,
                PaymentMethod = (Core.Enums.PaymentMethod)System.Enum.Parse(typeof(Core.Enums.PaymentMethod), normalizedPaymentMethod),
                Amount = newPaymentAmount,
                PaymentStatus = PaymentStatus.Recorded,
                ReferenceNumber = request.ReferenceNumber,
                PaidAt = DateTime.UtcNow,
                RecordedBy = GetActorUserId()
            };

            _dbContext.Payments.Add(payment);

            // TotalAmount is the authoritative discounted sale total and is not changed by payments.
            // Payments only reduce the outstanding balance tracked by the caller.

            // Single commit: add payment + update sale atomically
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Audit log
            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "PaymentRecorded",
                EntityName = "Payment",
                EntityId = payment.PaymentId,
                OldValues = null,
                NewValues = $"Amount: {newPaymentAmount:F2}, Method: {payment.PaymentMethod}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}