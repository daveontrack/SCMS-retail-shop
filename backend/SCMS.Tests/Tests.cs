using System;
using System.Threading;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Core.Enums;
using SCMS.Infrastructure.Data;
using SCMS.Infrastructure.Services;

namespace SCMS.Tests;

public class FakeCurrentUser : ICurrentUserService
{
    public Guid UserId { get; set; } = Guid.NewGuid();
    public string Role => "Administrator";
    public bool IsAuthenticated => true;
}

public class FakeStockLocking : IStockLockingService
{
    public Task LockProductAsync(Guid productId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task<int> CalculateCurrentStockAsync(Guid productId, CancellationToken cancellationToken = default) => Task.FromResult(0);
    public Task CreateStockMovementAsync(Guid productId, string movementType, int quantityChange, Guid? referenceId, string reason, Guid recordedBy) => Task.CompletedTask;
    public Task<bool> TryEnsureStockAvailableAsync(Guid productId, int quantity, CancellationToken cancellationToken = default) => Task.FromResult(true);
}

public class ScmsTests
{
    private static ScmsDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ScmsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ScmsDbContext(options);
    }

    private static async Task<(Guid actorId, Guid supplierId, Product product)> SeedAsync(ScmsDbContext db, int stock = 0)
    {
        var actorId = Guid.NewGuid();
        var role = new Role { RoleId = Guid.NewGuid(), RoleName = "Administrator" };
        db.Roles.Add(role);
        db.Users.Add(new User
        {
            UserId = actorId,
            RoleId = role.RoleId,
            Username = "actor",
            PasswordHash = "x",
            FullName = "Actor",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        var supplier = new Supplier
        {
            SupplierId = Guid.NewGuid(),
            SupplierName = "Supplier1",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Suppliers.Add(supplier);

        var product = new Product
        {
            ProductId = Guid.NewGuid(),
            Sku = "SKU1",
            ProductName = "Product1",
            SellingPrice = 10m,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Products.Add(product);

        if (stock != 0)
        {
            db.StockMovements.Add(new StockMovement
            {
                StockMovementId = Guid.NewGuid(),
                ProductId = product.ProductId,
                MovementType = "Seed",
                QuantityChange = stock,
                RecordedBy = actorId,
                CreatedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
        return (actorId, supplier.SupplierId, product);
    }

    [Fact]
    public async Task DraftPoItemRemoval_DoesNotCreateStockMovement()
    {
        using var db = CreateDb();
        var (actorId, supplierId, product) = await SeedAsync(db);
        var actor = new FakeCurrentUser { UserId = actorId };
        var poService = new PurchaseOrderService(db, new FakeStockLocking(), actor);

        var po = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = supplierId,
            Items = { new CreatePurchaseOrderItemRequest { ProductId = product.ProductId, QuantityOrdered = 5, UnitCost = 1m } }
        });

        var itemId = po.Items[0].PurchaseOrderItemId;
        await poService.RemoveItemAsync(po.PurchaseOrderId, itemId);

        Assert.Equal(0, await db.StockMovements.CountAsync());
    }

    [Fact]
    public async Task CancelPartiallyReceivedPo_PreservesReceivedStock()
    {
        using var db = CreateDb();
        var (actorId, supplierId, product) = await SeedAsync(db);
        var actor = new FakeCurrentUser { UserId = actorId };
        var poService = new PurchaseOrderService(db, new FakeStockLocking(), actor);
        var receiptService = new PurchaseReceiptService(db, new FakeStockLocking(), actor);

        var po = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = supplierId,
            Items = { new CreatePurchaseOrderItemRequest { ProductId = product.ProductId, QuantityOrdered = 5, UnitCost = 1m } }
        });
        await poService.SubmitAsync(po.PurchaseOrderId);
        await receiptService.CreateAsync(new CreatePurchaseReceiptRequest
        {
            PurchaseOrderId = po.PurchaseOrderId,
            Items = { new CreatePurchaseReceiptItemRequest { PurchaseOrderItemId = po.Items[0].PurchaseOrderItemId, QuantityReceived = 2 } }
        });

        await poService.CancelAsync(po.PurchaseOrderId, new CancelPurchaseOrderRequest { Reason = "test" });

        var movements = await db.StockMovements.Where(m => m.MovementType == "PurchaseReceiving").ToListAsync();
        Assert.Single(movements);
        Assert.Equal(2, movements[0].QuantityChange);
        var cancelledPo = await poService.GetByIdAsync(po.PurchaseOrderId);
        Assert.Equal("Cancelled", cancelledPo!.OrderStatus);
    }

    [Fact]
    public async Task ReceivingBeyondOrdered_Throws()
    {
        using var db = CreateDb();
        var (actorId, supplierId, product) = await SeedAsync(db);
        var actor = new FakeCurrentUser { UserId = actorId };
        var poService = new PurchaseOrderService(db, new FakeStockLocking(), actor);
        var receiptService = new PurchaseReceiptService(db, new FakeStockLocking(), actor);

        var po = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = supplierId,
            Items = { new CreatePurchaseOrderItemRequest { ProductId = product.ProductId, QuantityOrdered = 5, UnitCost = 1m } }
        });
        await poService.SubmitAsync(po.PurchaseOrderId);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            receiptService.CreateAsync(new CreatePurchaseReceiptRequest
            {
                PurchaseOrderId = po.PurchaseOrderId,
                Items = { new CreatePurchaseReceiptItemRequest { PurchaseOrderItemId = po.Items[0].PurchaseOrderItemId, QuantityReceived = 6 } }
            }));
    }

    [Fact]
    public async Task DuplicateReceiptPosting_DoesNotDuplicateStock()
    {
        using var db = CreateDb();
        var (actorId, supplierId, product) = await SeedAsync(db);
        var actor = new FakeCurrentUser { UserId = actorId };
        var poService = new PurchaseOrderService(db, new FakeStockLocking(), actor);
        var receiptService = new PurchaseReceiptService(db, new FakeStockLocking(), actor);

        var po = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = supplierId,
            Items = { new CreatePurchaseOrderItemRequest { ProductId = product.ProductId, QuantityOrdered = 5, UnitCost = 1m } }
        });
        await poService.SubmitAsync(po.PurchaseOrderId);
        var receipt = await receiptService.CreateAsync(new CreatePurchaseReceiptRequest
        {
            PurchaseOrderId = po.PurchaseOrderId,
            Items = { new CreatePurchaseReceiptItemRequest { PurchaseOrderItemId = po.Items[0].PurchaseOrderItemId, QuantityReceived = 5 } }
        });

        await receiptService.PostReceiveAsync(receipt.PurchaseReceiptId);

        Assert.Equal(1, await db.StockMovements.CountAsync(m => m.MovementType == "PurchaseReceiving"));
    }

    [Fact]
    public async Task NegativeAdjustment_Rejected()
    {
        using var db = CreateDb();
        var (actorId, _, product) = await SeedAsync(db);
        var actor = new FakeCurrentUser { UserId = actorId };
        var inventoryService = new InventoryService(db, new FakeStockLocking(), actor);

        var result = await inventoryService.RecordAdjustmentAsync(product.ProductId, -1, "test");

        Assert.False(result.Success);
        Assert.Equal(0, await db.StockMovements.CountAsync(m => m.MovementType == "InventoryAdjustment"));
    }

    [Fact]
    public async Task Reconciliation_DiscrepancyCalculated()
    {
        using var db = CreateDb();
        var (actorId, _, product) = await SeedAsync(db, 10);
        var actor = new FakeCurrentUser { UserId = actorId };
        var reconService = new StockReconciliationService(db, new FakeStockLocking(), actor);

        var recon = await reconService.CreateAsync(new CreateStockReconciliationRequest
        {
            ReconciliationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Items = { new CreateStockReconciliationItemRequest { ProductId = product.ProductId, PhysicalQuantity = 12, SystemQuantity = 999 } }
        });

        await reconService.PostAsync(recon.ReconciliationId);

        var item = (await reconService.GetByIdAsync(recon.ReconciliationId))!.Items[0];
        Assert.Equal(10, item.SystemQuantity);
        Assert.Equal(2, item.DifferenceQuantity);
        Assert.Equal(1, await db.StockMovements.CountAsync(m => m.ReferenceType == "StockReconciliation"));
    }

    [Fact]
    public async Task Reconciliation_CannotPostTwice()
    {
        using var db = CreateDb();
        var (actorId, _, product) = await SeedAsync(db, 10);
        var actor = new FakeCurrentUser { UserId = actorId };
        var reconService = new StockReconciliationService(db, new FakeStockLocking(), actor);

        var recon = await reconService.CreateAsync(new CreateStockReconciliationRequest
        {
            ReconciliationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Items = { new CreateStockReconciliationItemRequest { ProductId = product.ProductId, PhysicalQuantity = 10 } }
        });
        await reconService.PostAsync(recon.ReconciliationId);

        await Assert.ThrowsAsync<InvalidOperationException>(() => reconService.PostAsync(recon.ReconciliationId));
    }

    [Fact]
    public async Task Audit_UsesAuthenticatedActor()
    {
        using var db = CreateDb();
        var (actorId, supplierId, product) = await SeedAsync(db);
        var actor = new FakeCurrentUser { UserId = actorId };
        var poService = new PurchaseOrderService(db, new FakeStockLocking(), actor);

        var po = await poService.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = supplierId,
            Items = { new CreatePurchaseOrderItemRequest { ProductId = product.ProductId, QuantityOrdered = 1, UnitCost = 1m } }
        });

        var audit = await db.AuditLogs.FirstOrDefaultAsync(a => a.EntityId == po.PurchaseOrderId);
        Assert.NotNull(audit);
        Assert.Equal(actorId, audit!.ActorUserId);
    }
}
