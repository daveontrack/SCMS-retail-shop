using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SCMS.Core.Entities;
using SCMS.Core.Enums;

namespace SCMS.Infrastructure.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(x => x.RoleId);
        builder.Property(x => x.RoleId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.RoleName).IsRequired().HasMaxLength(30).HasColumnType("varchar(30)");
        builder.Property(x => x.Description).HasMaxLength(255).HasColumnType("varchar(255)");
        builder.HasIndex(x => x.RoleName).IsUnique();
    }
}

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.UserId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.RoleId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.Username).IsRequired().HasMaxLength(80).HasColumnType("varchar(80)");
        builder.Property(x => x.PasswordHash).IsRequired().HasColumnType("text");
        builder.Property(x => x.FullName).IsRequired().HasMaxLength(150).HasColumnType("varchar(150)");
        builder.Property(x => x.Phone).HasMaxLength(30).HasColumnType("varchar(30)");
        builder.Property(x => x.Email).HasMaxLength(150).HasColumnType("varchar(150)");
        builder.Property(x => x.IsActive).IsRequired().HasColumnType("boolean").HasDefaultValue(true);
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(x => x.UpdatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => x.Username).IsUnique();
        builder.HasIndex(x => x.Phone).IsUnique().HasFilter("\"Phone\" IS NOT NULL");
        builder.HasIndex(x => x.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL");

        builder.HasOne(x => x.Role).WithMany(x => x.Users).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.AuditLogId);
        builder.Property(x => x.AuditLogId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.ActorUserId).HasColumnType("uuid");
        builder.Property(x => x.Action).IsRequired().HasMaxLength(60).HasColumnType("varchar(60)");
        builder.Property(x => x.EntityName).IsRequired().HasMaxLength(80).HasColumnType("varchar(80)");
        builder.Property(x => x.EntityId).HasColumnType("uuid");
        var jsonConverter = new ValueConverter<string?, string?>(
            v => v == null ? null : JsonSerializer.Serialize(v, new JsonSerializerOptions()),
            v => v == null ? null : JsonSerializer.Deserialize<string>(v, new JsonSerializerOptions()));

        builder.Property(x => x.OldValues).HasConversion(jsonConverter).HasColumnType("jsonb");
        builder.Property(x => x.NewValues).HasConversion(jsonConverter).HasColumnType("jsonb");
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(x => x.ActorUser).WithMany(x => x.AuditLogs).HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.ActorUserId);
        builder.HasIndex(x => x.EntityName);
        builder.HasIndex(x => x.CreatedAt);
    }
}

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(x => x.CategoryId);
        builder.Property(x => x.CategoryId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CategoryName).IsRequired().HasMaxLength(100).HasColumnType("varchar(100)");
        builder.Property(x => x.Description).HasColumnType("text");
        builder.Property(x => x.IsActive).IsRequired().HasColumnType("boolean").HasDefaultValue(true);
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => x.CategoryName).IsUnique();
    }
}

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(x => x.ProductId);
        builder.Property(x => x.ProductId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CategoryId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.Sku).IsRequired().HasMaxLength(60).HasColumnType("varchar(60)");
        builder.Property(x => x.ProductName).IsRequired().HasMaxLength(160).HasColumnType("varchar(160)");
        builder.Property(x => x.Description).HasColumnType("text");
        builder.Property(x => x.Unit).IsRequired().HasMaxLength(20).HasColumnType("varchar(20)");
        builder.Property(x => x.SellingPrice).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)");
        builder.Property(x => x.ReorderLevel).IsRequired().HasColumnType("integer").HasDefaultValue(0);
        builder.Property(x => x.IsActive).IsRequired().HasColumnType("boolean").HasDefaultValue(true);
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(x => x.UpdatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => x.Sku).IsUnique();
        builder.HasIndex(x => x.ProductName);
        builder.HasIndex(x => x.CategoryId);

        builder.HasCheckConstraint("CK_Products_SellingPrice_NonNegative", "\"selling_price\" >= 0");
        builder.HasCheckConstraint("CK_Products_ReorderLevel_NonNegative", "\"reorder_level\" >= 0");

        builder.HasOne(x => x.Category).WithMany(x => x.Products).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.HasKey(x => x.CustomerId);
        builder.Property(x => x.CustomerId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.FullName).IsRequired().HasMaxLength(150).HasColumnType("varchar(150)");
        builder.Property(x => x.Phone).HasMaxLength(30).HasColumnType("varchar(30)");
        builder.Property(x => x.Email).HasMaxLength(150).HasColumnType("varchar(150)");
        builder.Property(x => x.Address).HasColumnType("text");
        builder.Property(x => x.Notes).HasColumnType("text");
        builder.Property(x => x.IsActive).IsRequired().HasColumnType("boolean").HasDefaultValue(true);
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => x.Phone).IsUnique().HasFilter("\"Phone\" IS NOT NULL");
        builder.HasIndex(x => x.FullName);
    }
}

public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");
        builder.HasKey(x => x.SupplierId);
        builder.Property(x => x.SupplierId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.SupplierName).IsRequired().HasMaxLength(160).HasColumnType("varchar(160)");
        builder.Property(x => x.ContactPerson).HasMaxLength(150).HasColumnType("varchar(150)");
        builder.Property(x => x.Phone).HasMaxLength(30).HasColumnType("varchar(30)");
        builder.Property(x => x.Email).HasMaxLength(150).HasColumnType("varchar(150)");
        builder.Property(x => x.Address).HasColumnType("text");
        builder.Property(x => x.IsActive).IsRequired().HasColumnType("boolean").HasDefaultValue(true);
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => x.SupplierName);
    }
}

public class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.ToTable("Sales");
        builder.HasKey(x => x.SaleId);
        builder.Property(x => x.SaleId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CustomerId).HasColumnType("uuid");
        builder.Property(x => x.CashierId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.LoyaltyDiscountId).HasColumnType("uuid");
        builder.Property(x => x.SaleNumber).IsRequired().HasMaxLength(40).HasColumnType("varchar(40)");
        builder.Property(x => x.SaleStatus).IsRequired().HasConversion<string>().HasMaxLength(20).HasColumnType("varchar(20)").HasDefaultValue(SaleStatus.Draft);
        builder.Property(x => x.Subtotal).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)").HasDefaultValue(0m);
        builder.Property(x => x.DiscountAmount).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)").HasDefaultValue(0m);
        builder.Property(x => x.TotalAmount).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)").HasDefaultValue(0m);
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(x => x.CompletedAt).HasColumnType("timestamptz");
        builder.Property(x => x.CancelledAt).HasColumnType("timestamptz");
        builder.Property(x => x.CancellationReason).HasColumnType("text");

        builder.HasIndex(x => x.SaleNumber).IsUnique();
        builder.HasIndex(x => x.CustomerId);
        builder.HasIndex(x => x.CashierId);
        builder.HasIndex(x => x.CreatedAt);

        builder.HasCheckConstraint("CK_Sales_SaleStatus", "\"sale_status\" IN ('Draft','Completed','Cancelled')");
        builder.HasCheckConstraint("CK_Sales_Subtotal_NonNegative", "\"subtotal\" >= 0");
        builder.HasCheckConstraint("CK_Sales_DiscountAmount_NonNegative", "\"discount_amount\" >= 0");
        builder.HasCheckConstraint("CK_Sales_TotalAmount_NonNegative", "\"total_amount\" >= 0");

        builder.HasOne(x => x.Customer).WithMany(x => x.Sales).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Cashier).WithMany(x => x.Sales).HasForeignKey(x => x.CashierId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LoyaltyDiscount).WithMany(x => x.Sales).HasForeignKey(x => x.LoyaltyDiscountId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
{
    public void Configure(EntityTypeBuilder<SaleItem> builder)
    {
        builder.ToTable("SaleItems");
        builder.HasKey(x => x.SaleItemId);
        builder.Property(x => x.SaleItemId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.SaleId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.ProductId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.Quantity).IsRequired().HasColumnType("integer");
        builder.Property(x => x.UnitPrice).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)");
        builder.Property(x => x.LineTotal).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)");
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => x.SaleId);
        builder.HasIndex(x => x.ProductId);

        builder.HasCheckConstraint("CK_SaleItems_Quantity_Positive", "\"quantity\" > 0");
        builder.HasCheckConstraint("CK_SaleItems_UnitPrice_NonNegative", "\"unit_price\" >= 0");
        builder.HasCheckConstraint("CK_SaleItems_LineTotal_NonNegative", "\"line_total\" >= 0");

        builder.HasOne(x => x.Sale).WithMany(x => x.SaleItems).HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Product).WithMany(x => x.SaleItems).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(x => x.PaymentId);
        builder.Property(x => x.PaymentId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.SaleId).IsRequired().HasColumnType("uuid");
        var paymentMethodConverter = new ValueConverter<PaymentMethod, string>(
            v => v == PaymentMethod.BankTransfer ? "Bank Transfer" : v.ToString(),
            v => v == "Bank Transfer" ? PaymentMethod.BankTransfer : Enum.Parse<PaymentMethod>(v));

        builder.Property(x => x.PaymentMethod)
            .IsRequired()
            .HasConversion(paymentMethodConverter)
            .HasMaxLength(30)
            .HasColumnType("varchar(30)");
        builder.Property(x => x.Amount).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)");
        builder.Property(x => x.PaymentStatus).IsRequired().HasConversion<string>().HasMaxLength(20).HasColumnType("varchar(20)").HasDefaultValue(PaymentStatus.Recorded);
        builder.Property(x => x.ReferenceNumber).HasMaxLength(100).HasColumnType("varchar(100)");
        builder.Property(x => x.PaidAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(x => x.RecordedBy).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.Notes).HasColumnType("text");

        builder.HasIndex(x => x.SaleId);
        builder.HasIndex(x => x.RecordedBy);

        builder.HasCheckConstraint("CK_Payments_PaymentMethod", "\"payment_method\" IN ('Cash','Bank Transfer','Telebirr','Chapa')");
        builder.HasCheckConstraint("CK_Payments_Amount_Positive", "\"amount\" > 0");
        builder.HasCheckConstraint("CK_Payments_PaymentStatus", "\"payment_status\" IN ('Recorded')");

        builder.HasOne(x => x.Sale).WithMany(x => x.Payments).HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RecordedByUser).WithMany().HasForeignKey(x => x.RecordedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.ToTable("PurchaseOrders");
        builder.HasKey(x => x.PurchaseOrderId);
        builder.Property(x => x.PurchaseOrderId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.SupplierId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.CreatedBy).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.OrderNumber).IsRequired().HasMaxLength(40).HasColumnType("varchar(40)");
        builder.Property(x => x.OrderStatus).IsRequired().HasConversion<string>().HasMaxLength(20).HasColumnType("varchar(20)").HasDefaultValue(PurchaseOrderStatus.Draft);
        builder.Property(x => x.OrderDate).IsRequired().HasColumnType("date").HasDefaultValueSql("CURRENT_DATE");
        builder.Property(x => x.ExpectedDate).HasColumnType("date");
        builder.Property(x => x.Notes).HasColumnType("text");
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => x.OrderNumber).IsUnique();
        builder.HasIndex(x => x.SupplierId);
        builder.HasIndex(x => x.CreatedBy);

        builder.HasCheckConstraint("CK_PurchaseOrders_OrderStatus", "\"order_status\" IN ('Draft','Ordered','PartiallyReceived','Received','Cancelled')");

        builder.HasOne(x => x.Supplier).WithMany(x => x.PurchaseOrders).HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CreatedByUser).WithMany(x => x.PurchaseOrders).HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseOrderItemConfiguration : IEntityTypeConfiguration<PurchaseOrderItem>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderItem> builder)
    {
        builder.ToTable("PurchaseOrderItems");
        builder.HasKey(x => x.PurchaseOrderItemId);
        builder.Property(x => x.PurchaseOrderItemId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.PurchaseOrderId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.ProductId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.QuantityOrdered).IsRequired().HasColumnType("integer");
        builder.Property(x => x.UnitCost).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)");
        builder.Property(x => x.LineTotal).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)");
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => x.PurchaseOrderId);
        builder.HasIndex(x => x.ProductId);

        builder.HasCheckConstraint("CK_PurchaseOrderItems_QuantityOrdered_Positive", "\"quantity_ordered\" > 0");
        builder.HasCheckConstraint("CK_PurchaseOrderItems_UnitCost_NonNegative", "\"unit_cost\" >= 0");
        builder.HasCheckConstraint("CK_PurchaseOrderItems_LineTotal_NonNegative", "\"line_total\" >= 0");

        builder.HasOne(x => x.PurchaseOrder).WithMany(x => x.PurchaseOrderItems).HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Product).WithMany(x => x.PurchaseOrderItems).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseReceiptConfiguration : IEntityTypeConfiguration<PurchaseReceipt>
{
    public void Configure(EntityTypeBuilder<PurchaseReceipt> builder)
    {
        builder.ToTable("PurchaseReceipts");
        builder.HasKey(x => x.PurchaseReceiptId);
        builder.Property(x => x.PurchaseReceiptId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.PurchaseOrderId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.ReceivedBy).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.ReceiptNumber).IsRequired().HasMaxLength(40).HasColumnType("varchar(40)");
        builder.Property(x => x.ReceivedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(x => x.Notes).HasColumnType("text");

        builder.HasIndex(x => x.ReceiptNumber).IsUnique();
        builder.HasIndex(x => x.PurchaseOrderId);
        builder.HasIndex(x => x.ReceivedBy);

        builder.HasOne(x => x.PurchaseOrder).WithMany(x => x.PurchaseReceipts).HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ReceivedByUser).WithMany().HasForeignKey(x => x.ReceivedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseReceiptItemConfiguration : IEntityTypeConfiguration<PurchaseReceiptItem>
{
    public void Configure(EntityTypeBuilder<PurchaseReceiptItem> builder)
    {
        builder.ToTable("PurchaseReceiptItems");
        builder.HasKey(x => x.PurchaseReceiptItemId);
        builder.Property(x => x.PurchaseReceiptItemId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.PurchaseReceiptId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.PurchaseOrderItemId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.QuantityReceived).IsRequired().HasColumnType("integer");
        builder.Property(x => x.UnitCost).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)");

        builder.HasIndex(x => x.PurchaseReceiptId);
        builder.HasIndex(x => x.PurchaseOrderItemId);

        builder.HasCheckConstraint("CK_PurchaseReceiptItems_QuantityReceived_Positive", "\"quantity_received\" > 0");
        builder.HasCheckConstraint("CK_PurchaseReceiptItems_UnitCost_NonNegative", "\"unit_cost\" >= 0");

        builder.HasOne(x => x.PurchaseReceipt).WithMany(x => x.PurchaseReceiptItems).HasForeignKey(x => x.PurchaseReceiptId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PurchaseOrderItem).WithMany(x => x.PurchaseReceiptItems).HasForeignKey(x => x.PurchaseOrderItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovements");
        builder.HasKey(x => x.StockMovementId);
        builder.Property(x => x.StockMovementId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.ProductId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.MovementType).IsRequired().HasMaxLength(30).HasColumnType("varchar(30)");
        builder.Property(x => x.QuantityChange).IsRequired().HasColumnType("integer");
        builder.Property(x => x.ReferenceType).HasMaxLength(40).HasColumnType("varchar(40)");
        builder.Property(x => x.ReferenceId).HasColumnType("uuid");
        builder.Property(x => x.RecordedBy).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.Reason).HasColumnType("text");
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => x.ProductId);
        builder.HasIndex(x => x.RecordedBy);
        builder.HasIndex(x => x.CreatedAt);

        builder.HasCheckConstraint("CK_StockMovements_QuantityChange_NonZero", "\"quantity_change\" <> 0");

        builder.HasOne(x => x.Product).WithMany(x => x.StockMovements).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RecordedByUser).WithMany(x => x.StockMovements).HasForeignKey(x => x.RecordedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockReconciliationConfiguration : IEntityTypeConfiguration<StockReconciliation>
{
    public void Configure(EntityTypeBuilder<StockReconciliation> builder)
    {
        builder.ToTable("StockReconciliations");
        builder.HasKey(x => x.ReconciliationId);
        builder.Property(x => x.ReconciliationId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CountedBy).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.ReconciliationDate).IsRequired().HasColumnType("date").HasDefaultValueSql("CURRENT_DATE");
        builder.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(20).HasColumnType("varchar(20)").HasDefaultValue(StockReconciliationStatus.Draft);
        builder.Property(x => x.Notes).HasColumnType("text");
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(x => x.CompletedAt).HasColumnType("timestamptz");

        builder.HasIndex(x => x.CountedBy);
        builder.HasIndex(x => x.ReconciliationDate);

        builder.HasCheckConstraint("CK_StockReconciliations_Status", "\"status\" IN ('Draft','Completed','Cancelled')");

        builder.HasOne(x => x.CountedByUser).WithMany(x => x.StockReconciliations).HasForeignKey(x => x.CountedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockReconciliationItemConfiguration : IEntityTypeConfiguration<StockReconciliationItem>
{
    public void Configure(EntityTypeBuilder<StockReconciliationItem> builder)
    {
        builder.ToTable("StockReconciliationItems");
        builder.HasKey(x => x.ReconciliationItemId);
        builder.Property(x => x.ReconciliationItemId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.ReconciliationId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.ProductId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.SystemQuantity).IsRequired().HasColumnType("integer");
        builder.Property(x => x.PhysicalQuantity).IsRequired().HasColumnType("integer");
        builder.Property(x => x.DifferenceQuantity).IsRequired().HasColumnType("integer");
        builder.Property(x => x.Notes).HasColumnType("text");

        builder.HasIndex(x => x.ReconciliationId);
        builder.HasIndex(x => x.ProductId);

        builder.HasCheckConstraint("CK_StockReconciliationItems_PhysicalQuantity_NonNegative", "\"physical_quantity\" >= 0");

        builder.HasOne(x => x.StockReconciliation).WithMany(x => x.StockReconciliationItems).HasForeignKey(x => x.ReconciliationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Product).WithMany(x => x.StockReconciliationItems).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class CustomerFeedbackConfiguration : IEntityTypeConfiguration<CustomerFeedback>
{
    public void Configure(EntityTypeBuilder<CustomerFeedback> builder)
    {
        builder.ToTable("CustomerFeedback");
        builder.HasKey(x => x.FeedbackId);
        builder.Property(x => x.FeedbackId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CustomerId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.RecordedBy).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.Rating).HasColumnType("integer");
        builder.Property(x => x.FeedbackText).IsRequired().HasColumnType("text");
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => x.CustomerId);
        builder.HasIndex(x => x.RecordedBy);

        builder.HasCheckConstraint("CK_CustomerFeedback_Rating_Range", "\"rating\" IS NULL OR (\"rating\" >= 1 AND \"rating\" <= 5)");

        builder.HasOne(x => x.Customer).WithMany(x => x.Feedback).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RecordedByUser).WithMany(x => x.RecordedFeedback).HasForeignKey(x => x.RecordedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

public class FollowUpConfiguration : IEntityTypeConfiguration<FollowUp>
{
    public void Configure(EntityTypeBuilder<FollowUp> builder)
    {
        builder.ToTable("FollowUps");
        builder.HasKey(x => x.FollowUpId);
        builder.Property(x => x.FollowUpId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CustomerId).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.AssignedTo).HasColumnType("uuid");
        builder.Property(x => x.CreatedBy).IsRequired().HasColumnType("uuid");
        builder.Property(x => x.Subject).IsRequired().HasMaxLength(160).HasColumnType("varchar(160)");
        builder.Property(x => x.Description).HasColumnType("text");
        builder.Property(x => x.DueAt).HasColumnType("timestamptz");
        builder.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(20).HasColumnType("varchar(20)").HasDefaultValue(FollowUpStatus.Open);
        builder.Property(x => x.CompletedAt).HasColumnType("timestamptz");
        builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamptz").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => x.CustomerId);
        builder.HasIndex(x => x.AssignedTo);
        builder.HasIndex(x => x.CreatedBy);

        builder.HasCheckConstraint("CK_FollowUps_Status", "\"status\" IN ('Open','InProgress','Completed','Cancelled')");

        builder.HasOne(x => x.Customer).WithMany(x => x.FollowUps).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.AssignedToUser).WithMany(x => x.AssignedFollowUps).HasForeignKey(x => x.AssignedTo).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CreatedByUser).WithMany(x => x.CreatedFollowUps).HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LoyaltyDiscountConfiguration : IEntityTypeConfiguration<LoyaltyDiscount>
{
    public void Configure(EntityTypeBuilder<LoyaltyDiscount> builder)
    {
        builder.ToTable("LoyaltyDiscounts");
        builder.HasKey(x => x.DiscountId);
        builder.Property(x => x.DiscountId).HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CustomerId).HasColumnType("uuid");
        builder.Property(x => x.DiscountName).IsRequired().HasMaxLength(120).HasColumnType("varchar(120)");
        builder.Property(x => x.DiscountType).IsRequired().HasConversion<string>().HasMaxLength(20).HasColumnType("varchar(20)");
        builder.Property(x => x.DiscountValue).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)");
        builder.Property(x => x.MinimumPurchase).IsRequired().HasPrecision(12, 2).HasColumnType("numeric(12,2)").HasDefaultValue(0m);
        builder.Property(x => x.IsActive).IsRequired().HasColumnType("boolean").HasDefaultValue(true);
        builder.Property(x => x.ValidFrom).HasColumnType("timestamptz");
        builder.Property(x => x.ValidUntil).HasColumnType("timestamptz");

        builder.HasIndex(x => x.CustomerId);

        builder.HasCheckConstraint("CK_LoyaltyDiscounts_DiscountValue_NonNegative", "\"discount_value\" >= 0");
        builder.HasCheckConstraint("CK_LoyaltyDiscounts_MinimumPurchase_NonNegative", "\"minimum_purchase\" >= 0");
        builder.HasCheckConstraint("CK_LoyaltyDiscounts_ValidRange", "\"valid_until\" IS NULL OR \"valid_from\" IS NULL OR \"valid_until\" > \"valid_from\"");

        builder.HasOne(x => x.Customer).WithMany(x => x.LoyaltyDiscounts).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}
