using SCMS.Core.Enums;

namespace SCMS.Core.Entities;

public class LoyaltyDiscount
{
    public Guid DiscountId { get; set; }
    public Guid? CustomerId { get; set; }
    public string DiscountName { get; set; } = null!;
    public DiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public decimal MinimumPurchase { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }

    public Customer? Customer { get; set; }
    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
}
