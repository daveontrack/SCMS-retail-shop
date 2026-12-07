using SCMS.Core.Enums;

namespace SCMS.Core.Entities;

public class Sale
{
    public Guid SaleId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid CashierId { get; set; }
    public Guid? LoyaltyDiscountId { get; set; }
    public string SaleNumber { get; set; } = null!;
    public SaleStatus SaleStatus { get; set; } = SaleStatus.Draft;
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }

    public Customer? Customer { get; set; }
    public User Cashier { get; set; } = null!;
    public LoyaltyDiscount? LoyaltyDiscount { get; set; }
    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
