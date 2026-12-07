namespace SCMS.Core.Entities;

public class PurchaseReceiptItem
{
    public Guid PurchaseReceiptItemId { get; set; }
    public Guid PurchaseReceiptId { get; set; }
    public Guid PurchaseOrderItemId { get; set; }
    public int QuantityReceived { get; set; }
    public decimal UnitCost { get; set; }

    public PurchaseReceipt PurchaseReceipt { get; set; } = null!;
    public PurchaseOrderItem PurchaseOrderItem { get; set; } = null!;
}
