using SCMS.Core.Enums;

namespace SCMS.Core.Entities;

public class StockReconciliation
{
    public Guid ReconciliationId { get; set; }
    public Guid CountedBy { get; set; }
    public DateOnly ReconciliationDate { get; set; }
    public StockReconciliationStatus Status { get; set; } = StockReconciliationStatus.Draft;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public User CountedByUser { get; set; } = null!;
    public ICollection<StockReconciliationItem> StockReconciliationItems { get; set; } = new List<StockReconciliationItem>();
}
