namespace SCMS.Core.Entities;

public class Customer
{
    public Guid CustomerId { get; set; }
    public string FullName { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
    public ICollection<CustomerFeedback> Feedback { get; set; } = new List<CustomerFeedback>();
    public ICollection<FollowUp> FollowUps { get; set; } = new List<FollowUp>();
    public ICollection<LoyaltyDiscount> LoyaltyDiscounts { get; set; } = new List<LoyaltyDiscount>();
}
