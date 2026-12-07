namespace SCMS.Core.Entities;

public class StockMovement
{
    public Guid StockMovementId { get; set; }
    public Guid ProductId { get; set; }
    public string MovementType { get; set; } = null!;
    public int QuantityChange { get; set; }
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public Guid RecordedBy { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }

    public Product Product { get; set; } = null!;
    public User RecordedByUser { get; set; } = null!;
}
