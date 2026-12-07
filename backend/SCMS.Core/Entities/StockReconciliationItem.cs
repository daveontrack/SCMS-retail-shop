namespace SCMS.Core.Entities;

public class StockReconciliationItem
{
    public Guid ReconciliationItemId { get; set; }
    public Guid ReconciliationId { get; set; }
    public Guid ProductId { get; set; }
    public int SystemQuantity { get; set; }
    public int PhysicalQuantity { get; set; }
    public int DifferenceQuantity { get; set; }
    public string? Notes { get; set; }

    public StockReconciliation StockReconciliation { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
