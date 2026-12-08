using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Core.Enums;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public static class DevelopmentDataSeeder
{
    private sealed class FakeCurrentUser : ICurrentUserService
    {
        public Guid UserId { get; set; }
        public string Role { get; set; } = "Administrator";
        public bool IsAuthenticated { get; set; } = true;
    }

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ScmsDbContext>();
        var hasher = sp.GetRequiredService<IPasswordHasher>();

        var adminUser = await EnsureRolesAndUsersAsync(db, hasher, cancellationToken);
        var fakeUser = new FakeCurrentUser { UserId = adminUser.UserId };

        var stockLocking = new StockLockingService(db);
        var categoryService = new CategoryService(db, fakeUser);
        var productService = new ProductService(db, fakeUser);
        var customerService = new CustomerService(db, fakeUser);
        var supplierService = new SupplierService(db, fakeUser);
        var loyaltyService = new LoyaltyDiscountService(db, fakeUser);
        var poService = new PurchaseOrderService(db, stockLocking, fakeUser);
        var receiptService = new PurchaseReceiptService(db, stockLocking, fakeUser);
        var inventoryService = new InventoryService(db, stockLocking, fakeUser);
        var reconService = new StockReconciliationService(db, stockLocking, fakeUser);
        var saleService = new SaleService(db, fakeUser, loyaltyService);
        var feedbackService = new CustomerFeedbackService(db, fakeUser);
        var followupService = new FollowUpService(db, fakeUser);

        await EnsureCategoriesAsync(categoryService, cancellationToken);
        var categories = await db.Categories.ToListAsync(cancellationToken);
        var catByName = categories.ToDictionary(c => c.CategoryName, c => c.CategoryId);

        await EnsureProductsAsync(productService, catByName, cancellationToken);
        var products = await db.Products.ToListAsync(cancellationToken);

        await EnsureCustomersAsync(customerService, cancellationToken);
        var customers = await db.Customers.ToListAsync(cancellationToken);

        await EnsureSuppliersAsync(supplierService, cancellationToken);
        var suppliers = await db.Suppliers.ToListAsync(cancellationToken);

        await EnsureLoyaltyDiscountsAsync(loyaltyService, customers, cancellationToken);

        await EnsurePurchasesAsync(poService, receiptService, products, suppliers, cancellationToken);

        await EnsureSalesAsync(saleService, products, customers, cancellationToken);

        await EnsureInventoryAdjustmentAsync(inventoryService, products, cancellationToken);

        await EnsureReconciliationAsync(reconService, products, fakeUser, cancellationToken);

        await EnsureFeedbackAndFollowupsAsync(feedbackService, followupService, customers, adminUser, cancellationToken);

        Console.WriteLine("Sample data seeding completed.");
    }

    private static async Task<User> EnsureRolesAndUsersAsync(ScmsDbContext db, IPasswordHasher hasher, CancellationToken ct)
    {
        var requiredRoles = new[]
        {
            ("Administrator", "Full system access."),
            ("Manager", "Management and reporting access."),
            ("Cashier", "Sales and customer access."),
            ("Inventory Staff", "Inventory, products, suppliers, and purchase access.")
        };

        foreach (var (name, desc) in requiredRoles)
        {
            if (!await db.Roles.AnyAsync(r => r.RoleName == name, ct))
            {
                db.Roles.Add(new Role { RoleName = name, Description = desc });
            }
        }
        await db.SaveChangesAsync(ct);

        var password = Environment.GetEnvironmentVariable("SCMS_SEED_PASSWORD");
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("SCMS_SEED_PASSWORD is required for development seeding.");
        if (password.Length < 8)
            throw new InvalidOperationException("SCMS_SEED_PASSWORD must be at least 8 characters.");

        var roleMap = await db.Roles.ToDictionaryAsync(r => r.RoleName, r => r.RoleId, ct);

        var users = new[]
        {
            ("admin", "System Administrator", "Administrator", "admin@scms.local"),
            ("manager", "Store Manager", "Manager", "manager@scms.local"),
            ("cashier", "Store Cashier", "Cashier", "cashier@scms.local"),
            ("inventory", "Inventory Staff", "Inventory Staff", "inventory@scms.local")
        };

        User? admin = null;
        foreach (var (username, fullName, roleName, email) in users)
        {
            var existing = await db.Users.FirstOrDefaultAsync(u => u.Username == username, ct);
            if (existing is null)
            {
                var user = new User
                {
                    UserId = Guid.NewGuid(),
                    RoleId = roleMap[roleName],
                    Username = username,
                    PasswordHash = hasher.HashPassword(password),
                    FullName = fullName,
                    Email = email,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                db.Users.Add(user);
                await db.SaveChangesAsync(ct);
                if (username == "admin") admin = user;
            }
            else
            {
                if (username == "admin") admin = existing;
            }
        }

        if (admin is null)
            admin = await db.Users.FirstAsync(u => u.Username == "admin", ct);

        return admin;
    }

    private static async Task EnsureCategoriesAsync(CategoryService svc, CancellationToken ct)
    {
        var existing = (await svc.GetAllAsync(ct)).Select(c => c.CategoryName).ToHashSet();
        var names = new[] { "Electronics", "Groceries", "Beverages", "Stationery" };
        foreach (var n in names)
        {
            if (existing.Contains(n)) continue;
            await svc.CreateAsync(new CreateCategoryRequest { CategoryName = n, Description = n + " category" }, ct);
        }
    }

    private static async Task EnsureProductsAsync(ProductService svc, Dictionary<string, Guid> catByName, CancellationToken ct)
    {
        var products = new[]
        {
            ("SKU-001", "Laptop", "Electronics", 45000m, 5, "piece"),
            ("SKU-002", "Mouse", "Electronics", 800m, 10, "piece"),
            ("SKU-003", "Rice 5kg", "Groceries", 650m, 20, "bag"),
            ("SKU-004", "Cooking Oil 1L", "Groceries", 320m, 15, "bottle"),
            ("SKU-005", "Orange Juice", "Beverages", 120m, 20, "bottle"),
            ("SKU-006", "Notebook", "Stationery", 45m, 30, "piece")
        };

        var existingSkus = (await svc.GetAllAsync(ct)).Select(p => p.Sku).ToHashSet();
        foreach (var (sku, name, cat, price, reorder, unit) in products)
        {
            if (existingSkus.Contains(sku)) continue;
            await svc.CreateAsync(new CreateProductRequest
            {
                CategoryId = catByName[cat],
                Sku = sku,
                ProductName = name,
                SellingPrice = price,
                ReorderLevel = reorder,
                Unit = unit,
                IsActive = true
            }, ct);
        }
    }

    private static async Task EnsureCustomersAsync(CustomerService svc, CancellationToken ct)
    {
        var customers = new[]
        {
            ("Abebe Kebede", "+251911000001", "abebe@example.com", "Addis Ababa"),
            ("Sara Mulu", "+251911000002", "sara@example.com", "Bahir Dar"),
            ("Dawit Tadesse", "+251911000003", "dawit@example.com", "Hawassa"),
            ("Meron Alemu", "+251911000004", "meron@example.com", "Mekelle")
        };
        var existing = (await svc.GetAllAsync(ct)).Select(c => c.FullName).ToHashSet();
        foreach (var (name, phone, email, address) in customers)
        {
            if (existing.Contains(name)) continue;
            await svc.CreateAsync(new CreateCustomerRequest
            {
                FullName = name,
                Phone = phone,
                Email = email,
                Address = address,
                IsActive = true
            }, ct);
        }
    }

    private static async Task EnsureSuppliersAsync(SupplierService svc, CancellationToken ct)
    {
        var suppliers = new[]
        {
            ("Ethio Supplies PLC", "John Doe", "+251922000001", "john@ethiosupplies.com", "Addis Ababa"),
            ("Global Traders", "Jane Smith", "+251922000002", "jane@globaltraders.com", "Dire Dawa")
        };
        var existing = (await svc.GetAllAsync(ct)).Select(s => s.SupplierName).ToHashSet();
        foreach (var (name, contact, phone, email, address) in suppliers)
        {
            if (existing.Contains(name)) continue;
            await svc.CreateAsync(new CreateSupplierRequest
            {
                SupplierName = name,
                ContactPerson = contact,
                Phone = phone,
                Email = email,
                Address = address,
                IsActive = true
            }, ct);
        }
    }

    private static async Task EnsureLoyaltyDiscountsAsync(LoyaltyDiscountService svc, List<Customer> customers, CancellationToken ct)
    {
        if ((await svc.GetAllAsync(ct)).Any()) return;

        var cust = customers.FirstOrDefault();
        await svc.CreateAsync(new CreateLoyaltyDiscountRequest
        {
            CustomerId = cust?.CustomerId,
            DiscountName = "Welcome 10%",
            DiscountType = "Percentage",
            DiscountValue = 10m,
            MinimumPurchase = 500m,
            IsActive = true
        }, ct);

        await svc.CreateAsync(new CreateLoyaltyDiscountRequest
        {
            DiscountName = "Fixed 100 ETB",
            DiscountType = "FixedAmount",
            DiscountValue = 100m,
            MinimumPurchase = 1000m,
            IsActive = true
        }, ct);

        await svc.CreateAsync(new CreateLoyaltyDiscountRequest
        {
            DiscountName = "Expired Promo",
            DiscountType = "Percentage",
            DiscountValue = 5m,
            MinimumPurchase = 0m,
            IsActive = false,
            ValidUntil = DateTime.UtcNow.AddDays(-1)
        }, ct);
    }

    private static async Task EnsurePurchasesAsync(PurchaseOrderService poSvc, PurchaseReceiptService receiptSvc, List<Product> products, List<Supplier> suppliers, CancellationToken ct)
    {
        if ((await poSvc.GetAllAsync(ct)).Any()) return;

        var supplier = suppliers.First();
        var laptop = products.First(p => p.Sku == "SKU-001");
        var mouse = products.First(p => p.Sku == "SKU-002");
        var rice = products.First(p => p.Sku == "SKU-003");

        var po = await poSvc.CreateAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = supplier.SupplierId,
            Notes = "Initial stock purchase",
            Items =
            {
                new CreatePurchaseOrderItemRequest { ProductId = laptop.ProductId, QuantityOrdered = 10, UnitCost = 40000m },
                new CreatePurchaseOrderItemRequest { ProductId = mouse.ProductId, QuantityOrdered = 20, UnitCost = 600m },
                new CreatePurchaseOrderItemRequest { ProductId = rice.ProductId, QuantityOrdered = 30, UnitCost = 550m }
            }
        }, ct);

        await poSvc.SubmitAsync(po.PurchaseOrderId, ct);

        var poItemIds = po.Items.Select(i => i.PurchaseOrderItemId).ToList();
        await receiptSvc.CreateAsync(new CreatePurchaseReceiptRequest
        {
            PurchaseOrderId = po.PurchaseOrderId,
            Notes = "Full receive",
            Items = po.Items.Select(i => new CreatePurchaseReceiptItemRequest
            {
                PurchaseOrderItemId = i.PurchaseOrderItemId,
                QuantityReceived = i.QuantityOrdered,
                UnitCost = i.UnitCost
            }).ToList()
        }, ct);
    }

    private static async Task EnsureSalesAsync(SaleService saleSvc, List<Product> products, List<Customer> customers, CancellationToken ct)
    {
        if ((await saleSvc.GetAllAsync(ct)).Any()) return;

        var laptop = products.First(p => p.Sku == "SKU-001");
        var mouse = products.First(p => p.Sku == "SKU-002");
        var juice = products.First(p => p.Sku == "SKU-005");
        var customer = customers.FirstOrDefault();

        // Sale 1
        var sale1 = await saleSvc.CreateAsync(new CreateSaleRequest
        {
            CustomerId = customer?.CustomerId,
            Items =
            {
                new CreateSaleItemRequest { ProductId = mouse.ProductId, Quantity = 2, UnitPrice = mouse.SellingPrice }
            }
        }, ct);
        await saleSvc.CompleteSaleAsync(sale1.SaleId, ct);
        var completedSale1 = await saleSvc.GetByIdAsync(sale1.SaleId, ct);
        await saleSvc.RecordPaymentAsync(sale1.SaleId, new CreatePaymentRequest
        {
            PaymentMethod = "Cash",
            Amount = completedSale1!.TotalAmount == 0 ? 1 : completedSale1.TotalAmount,
            RecordedBy = Guid.Empty
        }, ct);

        // Sale 2 (laptop)
        var sale2 = await saleSvc.CreateAsync(new CreateSaleRequest
        {
            Items =
            {
                new CreateSaleItemRequest { ProductId = laptop.ProductId, Quantity = 1, UnitPrice = laptop.SellingPrice }
            }
        }, ct);
        await saleSvc.CompleteSaleAsync(sale2.SaleId, ct);
        var completedSale2 = await saleSvc.GetByIdAsync(sale2.SaleId, ct);
        await saleSvc.RecordPaymentAsync(sale2.SaleId, new CreatePaymentRequest
        {
            PaymentMethod = "Bank Transfer",
            Amount = completedSale2!.TotalAmount == 0 ? 1 : completedSale2.TotalAmount,
            RecordedBy = Guid.Empty
        }, ct);
    }

    private static async Task EnsureInventoryAdjustmentAsync(InventoryService svc, List<Product> products, CancellationToken ct)
    {
        var mouse = products.FirstOrDefault(p => p.Sku == "SKU-002");
        if (mouse is null) return;
        try
        {
            await svc.RecordAdjustmentAsync(mouse.ProductId, -1, "Damaged item", ct);
        }
        catch { /* ignore if insufficient stock */ }
    }

    private static async Task EnsureReconciliationAsync(StockReconciliationService svc, List<Product> products, FakeCurrentUser actor, CancellationToken ct)
    {
        if ((await svc.GetAllAsync(ct)).Any()) return;
        var mouse = products.FirstOrDefault(p => p.Sku == "SKU-002");
        if (mouse is null) return;
        try
        {
            var recon = await svc.CreateAsync(new CreateStockReconciliationRequest
            {
                ReconciliationDate = DateOnly.FromDateTime(DateTime.UtcNow),
                Notes = "Sample reconciliation",
                Items =
                {
                    new CreateStockReconciliationItemRequest
                    {
                        ProductId = mouse.ProductId,
                        SystemQuantity = 0,
                        PhysicalQuantity = 0,
                        Notes = "Counted"
                    }
                }
            }, ct);
            await svc.PostAsync(recon.ReconciliationId, ct);
        }
        catch { /* ignore */ }
    }

    private static async Task EnsureFeedbackAndFollowupsAsync(CustomerFeedbackService fbSvc, FollowUpService fuSvc, List<Customer> customers, User admin, CancellationToken ct)
    {
        if (!(await fbSvc.GetAllAsync(ct)).Any())
        {
            var c = customers.FirstOrDefault();
            if (c is not null)
            {
                try
                {
                    await fbSvc.CreateAsync(new CreateCustomerFeedbackRequest
                    {
                        CustomerId = c.CustomerId,
                        Rating = 5,
                        FeedbackText = "Great service!"
                    }, ct);
                }
                catch { }
            }
        }

        if (!(await fuSvc.GetAllAsync(ct)).Any())
        {
            var c = customers.FirstOrDefault();
            if (c is not null)
            {
                try
                {
                    await fuSvc.CreateAsync(new CreateFollowUpRequest
                    {
                        CustomerId = c.CustomerId,
                        AssignedTo = admin.UserId,
                        Subject = "Follow up on purchase",
                        Description = "Check satisfaction",
                        DueAt = DateTime.UtcNow.AddDays(7),
                        Status = "Open"
                    }, ct);
                }
                catch { }
            }
        }
    }
}
