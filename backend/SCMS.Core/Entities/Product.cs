using System.ComponentModel.DataAnnotations.Schema;

namespace SCMS.Core.Entities;

public class Product
{
    public Guid ProductId { get; set; }
    public Guid CategoryId { get; set; }
    public string Sku { get; set; } = null!;
    public string ProductName { get; set; } = null!;
    public string? Description { get; set; }
    public string Unit { get; set; } = "piece";
    public decimal SellingPrice { get; set; }
    public int ReorderLevel { get; set; }
    [NotMapped]
    public int CurrentStock { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Category Category { get; set; } = null!;
    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
    public ICollection<PurchaseOrderItem> PurchaseOrderItems { get; set; } = new List<PurchaseOrderItem>();
    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
    public ICollection<StockReconciliationItem> StockReconciliationItems { get; set; } = new List<StockReconciliationItem>();
}
