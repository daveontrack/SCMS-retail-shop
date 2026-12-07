using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Core.Enums;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public class PurchaseOrderService : IPurchaseOrderService
{
    private readonly ScmsDbContext _dbContext;
    private readonly IStockLockingService _stockLocking;
    private readonly ICurrentUserService _currentUser;

    public PurchaseOrderService(ScmsDbContext dbContext, IStockLockingService stockLocking, ICurrentUserService currentUser)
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

    private static int CalculateQuantityReceived(
        ICollection<PurchaseReceipt> receipts,
        Guid poItemId)
    {
        int received = 0;
        foreach (var receipt in receipts)
        {
            foreach (var pri in receipt.PurchaseReceiptItems)
            {
                if (pri.PurchaseOrderItemId == poItemId)
                {
                    received += pri.QuantityReceived;
                }
            }
        }
        return received;
    }

    public async Task<IEnumerable<PurchaseOrderDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var pos = await _dbContext.PurchaseOrders
            .Include(p => p.Supplier)
            .Include(p => p.CreatedByUser)
            .Include(p => p.PurchaseOrderItems)
            .Include(p => p.PurchaseReceipts)
            .ToListAsync(cancellationToken);

        var result = pos.Select(p => new PurchaseOrderDto
        {
            PurchaseOrderId = p.PurchaseOrderId,
            OrderNumber = p.OrderNumber,
            SupplierId = p.SupplierId,
            SupplierName = p.Supplier?.SupplierName ?? string.Empty,
            CreatedBy = p.CreatedBy,
            CreatedByName = p.CreatedByUser?.FullName ?? string.Empty,
            OrderStatus = p.OrderStatus.ToString(),
            OrderDate = p.OrderDate,
            ExpectedDate = p.ExpectedDate,
            Notes = p.Notes,
            CreatedAt = p.CreatedAt,
            Items = p.PurchaseOrderItems.Select(pi => new PurchaseOrderItemDto
            {
                PurchaseOrderItemId = pi.PurchaseOrderItemId,
                ProductId = pi.ProductId,
                ProductName = pi.Product?.ProductName ?? string.Empty,
                QuantityOrdered = pi.QuantityOrdered,
                QuantityReceived = CalculateQuantityReceived(
                    p.PurchaseReceipts,
                    pi.PurchaseOrderItemId
                ),
                UnitCost = pi.UnitCost,
                LineTotal = pi.LineTotal,
                CreatedAt = pi.CreatedAt
            }).ToList(),
            Receipts = p.PurchaseReceipts.Select(pr => new PurchaseReceiptDto
            {
                PurchaseReceiptId = pr.PurchaseReceiptId,
                ReceiptNumber = pr.ReceiptNumber,
                ReceivedAt = pr.ReceivedAt,
                Notes = pr.Notes,
                Items = pr.PurchaseReceiptItems.Select(pri => new PurchaseReceiptItemDto
                {
                    PurchaseReceiptItemId = pri.PurchaseReceiptItemId,
                    PurchaseOrderItemId = pri.PurchaseOrderItemId,
                    QuantityReceived = pri.QuantityReceived,
                    UnitCost = pri.UnitCost
                }).ToList()
            }).ToList()
        }).ToList();

        return result;
    }

    public async Task<PurchaseOrderDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var po = await _dbContext.PurchaseOrders
            .Include(p => p.Supplier)
            .Include(p => p.CreatedByUser)
            .Include(p => p.PurchaseOrderItems)
            .Include(p => p.PurchaseReceipts)
            .FirstOrDefaultAsync(p => p.PurchaseOrderId == id, cancellationToken);

        if (po is null)
            return null;

        return new PurchaseOrderDto
        {
            PurchaseOrderId = po.PurchaseOrderId,
            OrderNumber = po.OrderNumber,
            SupplierId = po.SupplierId,
            SupplierName = po.Supplier?.SupplierName ?? string.Empty,
            CreatedBy = po.CreatedBy,
            CreatedByName = po.CreatedByUser?.FullName ?? string.Empty,
            OrderStatus = po.OrderStatus.ToString(),
            OrderDate = po.OrderDate,
            ExpectedDate = po.ExpectedDate,
            Notes = po.Notes,
            CreatedAt = po.CreatedAt,
            Items = po.PurchaseOrderItems.Select(pi => new PurchaseOrderItemDto
            {
                PurchaseOrderItemId = pi.PurchaseOrderItemId,
                ProductId = pi.ProductId,
                ProductName = pi.Product?.ProductName ?? string.Empty,
                QuantityOrdered = pi.QuantityOrdered,
                QuantityReceived = CalculateQuantityReceived(
                    po.PurchaseReceipts,
                    pi.PurchaseOrderItemId
                ),
                UnitCost = pi.UnitCost,
                LineTotal = pi.LineTotal,
                CreatedAt = pi.CreatedAt
            }).ToList(),
            Receipts = po.PurchaseReceipts.Select(pr => new PurchaseReceiptDto
            {
                PurchaseReceiptId = pr.PurchaseReceiptId,
                ReceiptNumber = pr.ReceiptNumber,
                ReceivedAt = pr.ReceivedAt,
                Notes = pr.Notes,
                Items = pr.PurchaseReceiptItems.Select(pri => new PurchaseReceiptItemDto
                {
                    PurchaseReceiptItemId = pri.PurchaseReceiptItemId,
                    PurchaseOrderItemId = pri.PurchaseOrderItemId,
                    QuantityReceived = pri.QuantityReceived,
                    UnitCost = pri.UnitCost
                }).ToList()
            }).ToList()
        };
    }

    public async Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var po = new PurchaseOrder
            {
                PurchaseOrderId = Guid.NewGuid(),
                OrderNumber = Guid.NewGuid().ToString("N").Substring(0, 12),
                SupplierId = request.SupplierId,
                CreatedBy = GetActorUserId(),
                OrderStatus = PurchaseOrderStatus.Draft,
                OrderDate = DateOnly.FromDateTime(DateTime.UtcNow),
                ExpectedDate = request.ExpectedDate,
                Notes = request.Notes,
                CreatedAt = DateTime.UtcNow,
                PurchaseOrderItems = new List<PurchaseOrderItem>()
            };

            _dbContext.PurchaseOrders.Add(po);

            if (request.Items != null && request.Items.Any())
            {
                foreach (var item in request.Items)
                {
                    var product = await _dbContext.Products.FindAsync(new object[] { item.ProductId }, cancellationToken);
                    if (product is null)
                        throw new KeyNotFoundException($"Product {item.ProductId} not found");

                    if (!product.IsActive)
                        throw new InvalidOperationException($"Product {item.ProductId} is inactive");

                    var unitCost = item.UnitCost;
                    if (unitCost <= 0)
                        unitCost = product.SellingPrice;

                    var lineTotal = unitCost * item.QuantityOrdered;

                    var poItem = new PurchaseOrderItem
                    {
                        PurchaseOrderItemId = Guid.NewGuid(),
                        PurchaseOrderId = po.PurchaseOrderId,
                        ProductId = item.ProductId,
                        QuantityOrdered = item.QuantityOrdered,
                        UnitCost = unitCost,
                        LineTotal = lineTotal,
                        CreatedAt = DateTime.UtcNow
                    };

                    _dbContext.PurchaseOrderItems.Add(poItem);
                }
            }

            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "PurchaseOrderCreated",
                EntityName = "PurchaseOrder",
                EntityId = po.PurchaseOrderId,
                NewValues = $"OrderNumber: {po.OrderNumber}, SupplierId: {po.SupplierId}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(po.PurchaseOrderId, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<PurchaseOrderDto> UpdateAsync(Guid id, UpdatePurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var po = await _dbContext.PurchaseOrders.FindAsync(new object[] { id }, cancellationToken);
            if (po is null)
                throw new KeyNotFoundException($"Purchase Order {id} not found");

            if (po.OrderStatus != PurchaseOrderStatus.Draft)
                throw new InvalidOperationException("Only draft purchase orders can have their items modified");

            po.Notes = request.Notes;

            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "PurchaseOrderUpdated",
                EntityName = "PurchaseOrder",
                EntityId = po.PurchaseOrderId,
                NewValues = $"Notes updated",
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

    public async Task<PurchaseOrderDto> AddItemAsync(Guid id, CreatePurchaseOrderItemRequest request, CancellationToken cancellationToken = default)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var po = await _dbContext.PurchaseOrders.FindAsync(new object[] { id }, cancellationToken);
            if (po is null)
                throw new KeyNotFoundException($"Purchase Order {id} not found");

            if (po.OrderStatus != PurchaseOrderStatus.Draft)
                throw new InvalidOperationException("Only draft purchase orders can have items added");

            var product = await _dbContext.Products.FindAsync(new object[] { request.ProductId }, cancellationToken);
            if (product is null)
                throw new KeyNotFoundException($"Product {request.ProductId} not found");

            if (!product.IsActive)
                throw new InvalidOperationException($"Product {request.ProductId} is inactive");

            if (request.QuantityOrdered <= 0)
                throw new InvalidOperationException("Ordered quantity must be greater than zero");

            if (request.UnitCost < 0)
                throw new InvalidOperationException("Unit cost must not be negative");

            var unitCost = request.UnitCost;
            if (unitCost <= 0)
                unitCost = product.SellingPrice;

            var lineTotal = unitCost * request.QuantityOrdered;

            var poItem = new PurchaseOrderItem
            {
                PurchaseOrderItemId = Guid.NewGuid(),
                PurchaseOrderId = po.PurchaseOrderId,
                ProductId = request.ProductId,
                QuantityOrdered = request.QuantityOrdered,
                UnitCost = unitCost,
                LineTotal = lineTotal,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.PurchaseOrderItems.Add(poItem);

            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "PurchaseOrderItemAdded",
                EntityName = "PurchaseOrderItem",
                EntityId = poItem.PurchaseOrderItemId,
                NewValues = $"ProductId: {request.ProductId}, Quantity: {request.QuantityOrdered}",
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

    public async Task<PurchaseOrderDto> RemoveItemAsync(Guid id, Guid itemId, CancellationToken cancellationToken = default)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var po = await _dbContext.PurchaseOrders
                .Include(p => p.PurchaseOrderItems)
                .FirstOrDefaultAsync(p => p.PurchaseOrderId == id, cancellationToken);

            if (po is null)
                throw new KeyNotFoundException($"Purchase Order {id} not found");

            if (po.OrderStatus != PurchaseOrderStatus.Draft)
                throw new InvalidOperationException("Only draft purchase orders can have items removed");

            var poItem = po.PurchaseOrderItems.FirstOrDefault(x => x.PurchaseOrderItemId == itemId);
            if (poItem is null)
                throw new KeyNotFoundException($"Purchase Order item {itemId} not found in purchase order {id}");

            // Draft PO items do not affect stock; no StockMovement is created.
            po.PurchaseOrderItems.Remove(poItem);
            _dbContext.PurchaseOrderItems.Remove(poItem);

            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "PurchaseOrderItemRemoved",
                EntityName = "PurchaseOrderItem",
                EntityId = itemId,
                OldValues = $"QuantityOrdered: {poItem.QuantityOrdered}",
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

    public async Task<PurchaseOrderDto> SubmitAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var po = await _dbContext.PurchaseOrders
                .Include(p => p.PurchaseOrderItems)
                .FirstOrDefaultAsync(p => p.PurchaseOrderId == id, cancellationToken);

            if (po is null)
                throw new KeyNotFoundException($"Purchase Order {id} not found");

            if (po.OrderStatus != PurchaseOrderStatus.Draft)
                throw new InvalidOperationException("Only draft purchase orders can be submitted");

            if (po.PurchaseOrderItems.Count == 0)
                throw new InvalidOperationException("Cannot submit an empty purchase order. Add at least one item before submitting.");

            po.OrderStatus = PurchaseOrderStatus.Ordered;

            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "PurchaseOrderSubmitted",
                EntityName = "PurchaseOrder",
                EntityId = po.PurchaseOrderId,
                NewValues = "Status: Ordered",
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

    public async Task<PurchaseOrderDto> CancelAsync(Guid id, CancelPurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var po = await _dbContext.PurchaseOrders
                .Include(p => p.PurchaseOrderItems)
                .FirstOrDefaultAsync(p => p.PurchaseOrderId == id, cancellationToken);

            if (po is null)
                throw new KeyNotFoundException($"Purchase Order {id} not found");

            if (po.OrderStatus == PurchaseOrderStatus.Cancelled)
                throw new InvalidOperationException("This purchase order has already been cancelled");

            if (po.OrderStatus == PurchaseOrderStatus.Received)
                throw new InvalidOperationException("Cannot cancel a received purchase order. All items have been received.");

            // Cancelling Ordered/PartiallyReceived only prevents future receiving;
            // already received stock movements are preserved.
            po.OrderStatus = PurchaseOrderStatus.Cancelled;

            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "PurchaseOrderCancelled",
                EntityName = "PurchaseOrder",
                EntityId = po.PurchaseOrderId,
                NewValues = $"Status: Cancelled, Reason: {request?.Reason}",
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