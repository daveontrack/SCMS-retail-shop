namespace SCMS.Core.Entities;

public class PurchaseReceipt
{
    public Guid PurchaseReceiptId { get; set; }
    public Guid PurchaseOrderId { get; set; }
    public Guid ReceivedBy { get; set; }
    public string ReceiptNumber { get; set; } = null!;
    public DateTime ReceivedAt { get; set; }
    public string? Notes { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public User ReceivedByUser { get; set; } = null!;
    public ICollection<PurchaseReceiptItem> PurchaseReceiptItems { get; set; } = new List<PurchaseReceiptItem>();
}
