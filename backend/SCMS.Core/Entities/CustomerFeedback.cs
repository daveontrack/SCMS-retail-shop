namespace SCMS.Core.Entities;

public class CustomerFeedback
{
    public Guid FeedbackId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid RecordedBy { get; set; }
    public int? Rating { get; set; }
    public string FeedbackText { get; set; } = null!;
    public DateTime CreatedAt { get; set; }

    public Customer Customer { get; set; } = null!;
    public User RecordedByUser { get; set; } = null!;
}
