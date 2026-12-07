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

public class PurchaseReceiptService : IPurchaseReceiptService
{
    private readonly ScmsDbContext _dbContext;
    private readonly IStockLockingService _stockLocking;
    private readonly ICurrentUserService _currentUser;

    public PurchaseReceiptService(ScmsDbContext dbContext, IStockLockingService stockLocking, ICurrentUserService currentUser)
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

    private static int CalculateCumulativeReceived(ICollection<PurchaseReceipt> receipts, Guid poItemId)
    {
        int total = 0;
        foreach (var receipt in receipts)
        {
            foreach (var pri in receipt.PurchaseReceiptItems)
            {
                if (pri.PurchaseOrderItemId == poItemId)
                {
                    total += pri.QuantityReceived;
                }
            }
        }
        return total;
    }

    public async Task<IEnumerable<PurchaseReceiptDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var receipts = await _dbContext.PurchaseReceipts
            .Include(p => p.PurchaseOrder)
            .Include(p => p.ReceivedByUser)
            .Include(p => p.PurchaseReceiptItems)
            .ToListAsync(cancellationToken);

        return receipts.Select(pr => new PurchaseReceiptDto
        {
            PurchaseReceiptId = pr.PurchaseReceiptId,
            ReceiptNumber = pr.ReceiptNumber,
            PurchaseOrderId = pr.PurchaseOrderId,
            PurchaseOrderNumber = pr.PurchaseOrder?.OrderNumber ?? string.Empty,
            ReceivedBy = pr.ReceivedBy,
            ReceivedByName = pr.ReceivedByUser?.FullName ?? string.Empty,
            ReceivedAt = pr.ReceivedAt,
            Notes = pr.Notes,
            Items = pr.PurchaseReceiptItems.Select(pri => new PurchaseReceiptItemDto
            {
                PurchaseReceiptItemId = pri.PurchaseReceiptItemId,
                PurchaseOrderItemId = pri.PurchaseOrderItemId,
                QuantityReceived = pri.QuantityReceived,
                UnitCost = pri.UnitCost
            }).ToList()
        }).ToList();
    }

    public async Task<PurchaseReceiptDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var receipt = await _dbContext.PurchaseReceipts
            .Include(p => p.PurchaseOrder)
            .Include(p => p.ReceivedByUser)
            .Include(p => p.PurchaseReceiptItems)
            .FirstOrDefaultAsync(p => p.PurchaseReceiptId == id, cancellationToken);

        if (receipt is null)
            return null;

        return new PurchaseReceiptDto
        {
            PurchaseReceiptId = receipt.PurchaseReceiptId,
            ReceiptNumber = receipt.ReceiptNumber,
            PurchaseOrderId = receipt.PurchaseOrderId,
            PurchaseOrderNumber = receipt.PurchaseOrder?.OrderNumber ?? string.Empty,
            ReceivedBy = receipt.ReceivedBy,
            ReceivedByName = receipt.ReceivedByUser?.FullName ?? string.Empty,
            ReceivedAt = receipt.ReceivedAt,
            Notes = receipt.Notes,
            Items = receipt.PurchaseReceiptItems.Select(pri => new PurchaseReceiptItemDto
            {
                PurchaseReceiptItemId = pri.PurchaseReceiptItemId,
                PurchaseOrderItemId = pri.PurchaseOrderItemId,
                QuantityReceived = pri.QuantityReceived,
                UnitCost = pri.UnitCost
            }).ToList()
        };
    }

    public async Task<PurchaseReceiptDto> CreateAsync(CreatePurchaseReceiptRequest request, CancellationToken cancellationToken = default)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var po = await _dbContext.PurchaseOrders
                .Include(p => p.PurchaseOrderItems)
                .FirstOrDefaultAsync(p => p.PurchaseOrderId == request.PurchaseOrderId, cancellationToken);

            if (po is null)
                throw new KeyNotFoundException($"Purchase Order {request.PurchaseOrderId} not found");

            if (po.OrderStatus != PurchaseOrderStatus.Ordered && po.OrderStatus != PurchaseOrderStatus.PartiallyReceived)
                throw new InvalidOperationException($"Cannot receive items for a {po.OrderStatus} purchase order. Only Ordered or PartiallyReceived orders can be received.");

            if (request.Items == null || !request.Items.Any())
                throw new InvalidOperationException("At least one receipt item must be provided");

            var existingReceipts = await _dbContext.PurchaseReceipts
                .Where(r => r.PurchaseOrderId == request.PurchaseOrderId)
                .ToListAsync(cancellationToken);

            var stockMovements = new List<StockMovement>();

            foreach (var item in request.Items)
            {
                var poItem = po.PurchaseOrderItems.FirstOrDefault(x => x.PurchaseOrderItemId == item.PurchaseOrderItemId);
                if (poItem is null)
                    throw new KeyNotFoundException($"Purchase Order item {item.PurchaseOrderItemId} not found in this purchase order");

                if (item.QuantityReceived <= 0)
                    throw new InvalidOperationException($"Received quantity must be greater than zero for item {item.PurchaseOrderItemId}");

                int cumulativeReceived = CalculateCumulativeReceived(existingReceipts, item.PurchaseOrderItemId);
                int newCumulative = cumulativeReceived + item.QuantityReceived;

                if (newCumulative > poItem.QuantityOrdered)
                    throw new InvalidOperationException($"Cumulative received quantity ({newCumulative}) exceeds ordered quantity ({poItem.QuantityOrdered}) for item {item.PurchaseOrderItemId}");

                await _stockLocking.LockProductAsync(poItem.ProductId, cancellationToken);

                var movement = new StockMovement
                {
                    StockMovementId = Guid.NewGuid(),
                    ProductId = poItem.ProductId,
                    MovementType = "PurchaseReceiving",
                    QuantityChange = item.QuantityReceived,
                    ReferenceId = null,
                    Reason = "Purchase order item receiving",
                    RecordedBy = GetActorUserId(),
                    CreatedAt = DateTime.UtcNow
                };

                stockMovements.Add(movement);
            }

            var receipt = new PurchaseReceipt
            {
                PurchaseReceiptId = Guid.NewGuid(),
                PurchaseOrderId = po.PurchaseOrderId,
                ReceivedBy = GetActorUserId(),
                ReceiptNumber = Guid.NewGuid().ToString("N").Substring(0, 12),
                ReceivedAt = DateTime.UtcNow,
                Notes = request.Notes,
                PurchaseReceiptItems = new List<PurchaseReceiptItem>()
            };

            int itemIndex = 0;
            foreach (var item in request.Items)
            {
                var poItem = po.PurchaseOrderItems.FirstOrDefault(x => x.PurchaseOrderItemId == item.PurchaseOrderItemId);
                if (poItem is null)
                    throw new KeyNotFoundException($"Purchase Order item {item.PurchaseOrderItemId} not found in this purchase order");

                var receiptItem = new PurchaseReceiptItem
                {
                    PurchaseReceiptItemId = Guid.NewGuid(),
                    PurchaseReceiptId = receipt.PurchaseReceiptId,
                    PurchaseOrderItemId = poItem.PurchaseOrderItemId,
                    QuantityReceived = item.QuantityReceived,
                    UnitCost = poItem.UnitCost
                };

                stockMovements[itemIndex].ReferenceId = receipt.PurchaseReceiptId;
                receipt.PurchaseReceiptItems.Add(receiptItem);
                itemIndex++;
            }

            _dbContext.PurchaseReceipts.Add(receipt);
            _dbContext.StockMovements.AddRange(stockMovements);

            // Update PO status based on cumulative received quantities
            int totalOrdered = po.PurchaseOrderItems.Sum(x => x.QuantityOrdered);
            int totalReceivedAfter = existingReceipts.Sum(r => r.PurchaseReceiptItems.Sum(i => i.QuantityReceived))
                + request.Items.Sum(i => i.QuantityReceived);

            var previousStatus = po.OrderStatus;
            if (totalReceivedAfter >= totalOrdered)
            {
                po.OrderStatus = PurchaseOrderStatus.Received;
            }
            else
            {
                po.OrderStatus = PurchaseOrderStatus.PartiallyReceived;
            }

            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "PurchaseReceiptCreated",
                EntityName = "PurchaseReceipt",
                EntityId = receipt.PurchaseReceiptId,
                NewValues = $"PurchaseOrderId: {po.PurchaseOrderId}, Items: {request.Items.Count}, POStatus: {po.OrderStatus}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(receipt.PurchaseReceiptId, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<PurchaseReceiptDto> PostReceiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var receipt = await _dbContext.PurchaseReceipts
            .Include(p => p.PurchaseOrder)
                .ThenInclude(po => po.PurchaseOrderItems)
            .Include(p => p.PurchaseReceiptItems)
            .FirstOrDefaultAsync(p => p.PurchaseReceiptId == id, cancellationToken);

        if (receipt is null)
            throw new KeyNotFoundException($"Purchase Receipt {id} not found");

        if (receipt.PurchaseOrder is null)
            throw new KeyNotFoundException($"Purchase Order for receipt {id} not found");

        // Stock movements are created during receipt creation; do not duplicate here.
        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var previousStatus = receipt.PurchaseOrder.OrderStatus;

            int totalOrdered = receipt.PurchaseOrder.PurchaseOrderItems.Sum(x => x.QuantityOrdered);
            var allReceipts = await _dbContext.PurchaseReceipts
                .Where(r => r.PurchaseOrderId == receipt.PurchaseOrderId)
                .ToListAsync(cancellationToken);
            int totalReceived = allReceipts.Sum(r => r.PurchaseReceiptItems.Sum(i => i.QuantityReceived));

            if (totalReceived >= totalOrdered)
            {
                receipt.PurchaseOrder.OrderStatus = PurchaseOrderStatus.Received;
            }
            else
            {
                receipt.PurchaseOrder.OrderStatus = PurchaseOrderStatus.PartiallyReceived;
            }

            // Audit only if status actually changed to avoid duplicate audit events
            if (previousStatus != receipt.PurchaseOrder.OrderStatus)
            {
                await _dbContext.AuditLogs.AddAsync(new AuditLog
                {
                    AuditLogId = Guid.NewGuid(),
                    ActorUserId = GetActorUserId(),
                    Action = "PurchaseReceiptPosted",
                    EntityName = "PurchaseReceipt",
                    EntityId = receipt.PurchaseReceiptId,
                    NewValues = $"POStatus: {receipt.PurchaseOrder.OrderStatus}",
                    CreatedAt = DateTime.UtcNow
                }, cancellationToken);
            }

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