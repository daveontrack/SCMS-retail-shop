namespace SCMS.Application.DTOs;

public class RoleDto
{
    public Guid RoleId { get; set; }
    public string RoleName { get; set; } = null!;
    public string? Description { get; set; }
}

public class CreateRoleRequest
{
    public string RoleName { get; set; } = null!;
    public string? Description { get; set; }
}

public class EmployeeDto
{
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
    public string? RoleName { get; set; }
    public string Username { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateEmployeeRequest
{
    public string Username { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public Guid RoleId { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
}

public class UpdateEmployeeRequest : CreateEmployeeRequest
{
    public Guid UserId { get; set; }
}

public class CategoryDto
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateCategoryRequest
{
    public string CategoryName { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public class UpdateCategoryRequest
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = null!;
    public string? Description { get; set; }
}

public class ProductDto
{
    public Guid ProductId { get; set; }
    public Guid CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string Sku { get; set; } = null!;
    public string ProductName { get; set; } = null!;
    public string? Description { get; set; }
    public decimal SellingPrice { get; set; }
    public int ReorderLevel { get; set; }
    public int CurrentStock { get; set; }
    public string Unit { get; set; } = "piece";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateProductRequest
{
    public Guid CategoryId { get; set; }
    public string Sku { get; set; } = null!;
    public string ProductName { get; set; } = null!;
    public string? Description { get; set; }
    public decimal SellingPrice { get; set; }
    public int ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;
    public string Unit { get; set; } = "piece";
    public int CurrentStock { get; set; }
}

public class UpdateProductRequest
{
    public Guid ProductId { get; set; }
    public Guid CategoryId { get; set; }
    public string Sku { get; set; } = null!;
    public string ProductName { get; set; } = null!;
    public string? Description { get; set; }
    public decimal SellingPrice { get; set; }
    public string Unit { get; set; } = "piece";
    public int ReorderLevel { get; set; }
    public int CurrentStock { get; set; }
    public bool IsActive { get; set; }
}

public class CustomerDto
{
    public Guid CustomerId { get; set; }
    public string FullName { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateCustomerRequest
{
    public string FullName { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
}

public class UpdateCustomerRequest
{
    public Guid CustomerId { get; set; }
    public string FullName { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; }
}

public class SupplierDto
{
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = null!;
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateSupplierRequest
{
    public string SupplierName { get; set; } = null!;
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
}

public class UpdateSupplierRequest
{
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = null!;
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; }
}

public class SaleItemDto
{
    public Guid SaleItemId { get; set; }
    public Guid ProductId { get; set; }
    public string? ProductName { get; set; }
    public string? Sku { get; set; }
    public string? Unit { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PaymentDto
{
    public Guid PaymentId { get; set; }
    public string PaymentMethod { get; set; } = null!;
    public decimal Amount { get; set; }
    public string PaymentStatus { get; set; } = null!;
    public string? ReferenceNumber { get; set; }
    public DateTime PaidAt { get; set; }
    public Guid RecordedBy { get; set; }
    public string? RecordedByName { get; set; }
    public string? Notes { get; set; }
}

public class SaleDto
{
    public Guid SaleId { get; set; }
    public string SaleNumber { get; set; } = null!;
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public Guid CashierId { get; set; }
    public string? CashierName { get; set; }
    public Guid? LoyaltyDiscountId { get; set; }
    public string SaleStatus { get; set; } = null!;
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    public List<SaleItemDto> Items { get; set; } = new();
    public List<PaymentDto> Payments { get; set; } = new();
}

public class CreateSaleRequest
{
    public Guid? CustomerId { get; set; }
    public Guid? LoyaltyDiscountId { get; set; }
    public List<CreateSaleItemRequest> Items { get; set; } = new();
}

public class CreateSaleItemRequest
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class CreatePaymentRequest
{
    public string PaymentMethod { get; set; } = null!;
    public decimal Amount { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public Guid RecordedBy { get; set; }
}

public class RemoveSaleItemRequest
{
    public Guid SaleItemId { get; set; }
}

public class CancelSaleRequest
{
    public string? Reason { get; set; }
}

public class PurchaseOrderItemDto
{
    public Guid PurchaseOrderItemId { get; set; }
    public Guid ProductId { get; set; }
    public string? ProductName { get; set; }
    public int QuantityOrdered { get; set; }
    public int QuantityReceived { get; set; }
    public decimal UnitCost { get; set; }
    public decimal LineTotal { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PurchaseReceiptItemDto
{
    public Guid PurchaseReceiptItemId { get; set; }
    public Guid PurchaseOrderItemId { get; set; }
    public int QuantityReceived { get; set; }
    public decimal UnitCost { get; set; }
}

public class PurchaseReceiptDto
{
    public Guid PurchaseReceiptId { get; set; }
    public string ReceiptNumber { get; set; } = null!;
    public Guid PurchaseOrderId { get; set; }
    public string? PurchaseOrderNumber { get; set; }
    public Guid ReceivedBy { get; set; }
    public string? ReceivedByName { get; set; }
    public DateTime ReceivedAt { get; set; }
    public string? Notes { get; set; }
    public List<PurchaseReceiptItemDto> Items { get; set; } = new();
}

public class PurchaseOrderDto
{
    public Guid PurchaseOrderId { get; set; }
    public string OrderNumber { get; set; } = null!;
    public Guid SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public Guid CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public string OrderStatus { get; set; } = null!;
    public DateOnly OrderDate { get; set; }
    public DateOnly? ExpectedDate { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<PurchaseOrderItemDto> Items { get; set; } = new();
    public List<PurchaseReceiptDto> Receipts { get; set; } = new();
}

public class CreatePurchaseOrderRequest
{
    public Guid SupplierId { get; set; }
    public DateOnly? ExpectedDate { get; set; }
    public string? Notes { get; set; }
    public List<CreatePurchaseOrderItemRequest> Items { get; set; } = new();
}

public class CreatePurchaseOrderItemRequest
{
    public Guid ProductId { get; set; }
    public int QuantityOrdered { get; set; }
    public decimal UnitCost { get; set; }
}

public class CreatePurchaseReceiptRequest
{
    public Guid PurchaseOrderId { get; set; }
    public string? Notes { get; set; }
    public List<CreatePurchaseReceiptItemRequest> Items { get; set; } = new();
}

public class UpdatePurchaseOrderRequest
{
    public string? Notes { get; set; }
}

public class CancelPurchaseOrderRequest
{
    public string? Reason { get; set; }
}

public class CreatePurchaseReceiptItemRequest
{
    public Guid PurchaseOrderItemId { get; set; }
    public int QuantityReceived { get; set; }
    public decimal UnitCost { get; set; }
}

public class StockMovementDto
{
    public Guid StockMovementId { get; set; }
    public Guid ProductId { get; set; }
    public string? ProductName { get; set; }
    public string MovementType { get; set; } = null!;
    public int QuantityChange { get; set; }
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public Guid RecordedBy { get; set; }
    public string? RecordedByName { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdjustmentResultDto
{
    public bool Success { get; set; }
    public int NewStock { get; set; }
    public string ProductName { get; set; } = null!;
    public string Message { get; set; } = null!;
    public string? ErrorMessage { get; set; }
}

public class StockLevelDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public string Sku { get; set; } = null!;
    public string? CategoryName { get; set; }
    public int CurrentStock { get; set; }
    public int ReorderLevel { get; set; }
    public bool IsLowStock { get; set; }
}

public class StockReconciliationItemDto
{
    public Guid ReconciliationItemId { get; set; }
    public Guid ProductId { get; set; }
    public string? ProductName { get; set; }
    public int SystemQuantity { get; set; }
    public int PhysicalQuantity { get; set; }
    public int DifferenceQuantity { get; set; }
    public string? Notes { get; set; }
}

public class StockReconciliationDto
{
    public Guid ReconciliationId { get; set; }
    public Guid CountedBy { get; set; }
    public string? CountedByName { get; set; }
    public DateOnly ReconciliationDate { get; set; }
    public string Status { get; set; } = null!;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<StockReconciliationItemDto> Items { get; set; } = new();
}

public class CreateStockReconciliationRequest
{
    public DateOnly ReconciliationDate { get; set; }
    public string? Notes { get; set; }
    public List<CreateStockReconciliationItemRequest> Items { get; set; } = new();
}

public class CreateStockReconciliationItemRequest
{
    public Guid ProductId { get; set; }
    public int SystemQuantity { get; set; }
    public int PhysicalQuantity { get; set; }
    public string? Notes { get; set; }
}

public class CustomerFeedbackDto
{
    public Guid FeedbackId { get; set; }
    public Guid CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public Guid RecordedBy { get; set; }
    public string? RecordedByName { get; set; }
    public int? Rating { get; set; }
    public string FeedbackText { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

public class CreateCustomerFeedbackRequest
{
    public Guid CustomerId { get; set; }
    public int? Rating { get; set; }
    public string FeedbackText { get; set; } = null!;
}

public class FollowUpDto
{
    public Guid FollowUpId { get; set; }
    public Guid CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public Guid? AssignedTo { get; set; }
    public string? AssignedToName { get; set; }
    public Guid CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public string Subject { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime? DueAt { get; set; }
    public string Status { get; set; } = null!;
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateFollowUpRequest
{
    public Guid CustomerId { get; set; }
    public Guid? AssignedTo { get; set; }
    public string Subject { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime? DueAt { get; set; }
    public string Status { get; set; } = "Open";
}

public class LoyaltyDiscountDto
{
    public Guid DiscountId { get; set; }
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string DiscountName { get; set; } = null!;
    public string DiscountType { get; set; } = null!;
    public decimal DiscountValue { get; set; }
    public decimal MinimumPurchase { get; set; }
    public bool IsActive { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }
}

public class CreateLoyaltyDiscountRequest
{
    public Guid? CustomerId { get; set; }
    public string DiscountName { get; set; } = null!;
    public string DiscountType { get; set; } = null!;
    public decimal DiscountValue { get; set; }
    public decimal MinimumPurchase { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }
}

public class ReceiptItemDto
{
    public string ProductName { get; set; } = null!;
    public string? Sku { get; set; }
    public int Quantity { get; set; }
    public string Unit { get; set; } = "piece";
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public class ReceiptPaymentDto
{
    public string PaymentMethod { get; set; } = null!;
    public decimal Amount { get; set; }
    public string? ReferenceNumber { get; set; }
    public DateTime PaidAt { get; set; }
}

public class ReceiptDto
{
    public Guid SaleId { get; set; }
    public string SaleNumber { get; set; } = null!;
    public DateTime SaleDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public Guid? CashierId { get; set; }
    public string? CashierName { get; set; }
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string SaleStatus { get; set; } = null!;
    public List<ReceiptItemDto> Items { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal OutstandingBalance { get; set; }
    public decimal ChangeDue { get; set; }
    public List<ReceiptPaymentDto> Payments { get; set; } = new();
}

public class DailySalesReportDto
{
    public DateOnly Date { get; set; }
    public int SalesCount { get; set; }
    public decimal TotalSalesAmount { get; set; }
    public decimal TotalDiscountAmount { get; set; }
    public decimal TotalPaymentsReceived { get; set; }
    public decimal OutstandingBalance { get; set; }
    public decimal AverageSaleValue { get; set; }
}

public class SalesSummaryDto
{
    public int TotalCompletedSales { get; set; }
    public int TotalCancelledSales { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal AverageSaleValue { get; set; }
}

public class PaymentSummaryDto
{
    public decimal TotalPaymentsReceived { get; set; }
    public decimal CashPayments { get; set; }
    public decimal BankTransferPayments { get; set; }
    public decimal TelebirrPayments { get; set; }
    public decimal ChapaPayments { get; set; }
    public decimal OutstandingBalances { get; set; }
}

public class ProductSalesReportDto
{
    public List<ProductSalesEntry> Products { get; set; } = new();
    public decimal TotalRevenue { get; set; }
    public int TotalItemsSold { get; set; }
    public ProductSalesEntry? BestSellingProduct { get; set; }

    public class ProductSalesEntry
    {
        public Guid ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
    }
}

public class CurrentStockReportDto
{
    public List<StockEntry> StockEntries { get; set; } = new();
    public int TotalProducts { get; set; }
    public int TotalLowStockItems { get; set; }

    public class StockEntry
    {
        public Guid ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public string CategoryName { get; set; } = null!;
        public string Sku { get; set; } = null!;
        public int CurrentStock { get; set; }
        public int ReorderLevel { get; set; }
        public bool IsLowStock { get; set; }
    }
}
