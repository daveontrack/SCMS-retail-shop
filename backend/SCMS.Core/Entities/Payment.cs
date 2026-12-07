using SCMS.Core.Enums;

namespace SCMS.Core.Entities;

public class Payment
{
    public Guid PaymentId { get; set; }
    public Guid SaleId { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public decimal Amount { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Recorded;
    public string? ReferenceNumber { get; set; }
    public DateTime PaidAt { get; set; }
    public Guid RecordedBy { get; set; }
    public string? Notes { get; set; }

    public Sale Sale { get; set; } = null!;
    public User RecordedByUser { get; set; } = null!;
}
