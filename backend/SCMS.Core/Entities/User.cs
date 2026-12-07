using SCMS.Core.Enums;

namespace SCMS.Core.Entities;

public class User
{
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
    public string Username { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Role Role { get; set; } = null!;
    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
    public ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();
    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
    public ICollection<StockReconciliation> StockReconciliations { get; set; } = new List<StockReconciliation>();
    public ICollection<CustomerFeedback> RecordedFeedback { get; set; } = new List<CustomerFeedback>();
    public ICollection<FollowUp> AssignedFollowUps { get; set; } = new List<FollowUp>();
    public ICollection<FollowUp> CreatedFollowUps { get; set; } = new List<FollowUp>();
}
