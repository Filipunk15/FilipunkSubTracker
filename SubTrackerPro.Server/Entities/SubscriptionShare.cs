using SubTrackerPro.Server.Entities;

namespace SubTrackerPro.Server.Entities.Configuration;

public enum ShareStatus { Pending, Accepted, Declined }

public class SubscriptionShare
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SubscriptionId { get; set; }
    public SubscriptionEntity Subscription { get; set; } = null!;

    public string InvitedEmail { get; set; } = "";
    public Guid? InvitedUserId { get; set; }
    public ApplicationUser? InvitedUser { get; set; }

    public decimal? CustomPercentage { get; set; }
    public ShareStatus Status { get; set; } = ShareStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }
}