using SCMS.Core.Enums;

namespace SCMS.Core.Entities;

public class FollowUp
{
    public Guid FollowUpId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? AssignedTo { get; set; }
    public Guid CreatedBy { get; set; }
    public string Subject { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime? DueAt { get; set; }
    public FollowUpStatus Status { get; set; } = FollowUpStatus.Open;
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public Customer Customer { get; set; } = null!;
    public User? AssignedToUser { get; set; }
    public User CreatedByUser { get; set; } = null!;
}
