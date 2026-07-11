using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Entities.Configuration;

namespace SubTrackerPro.Server.Entities;

public class SubscriptionMemberShare
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SubscriptionId { get; set; }
    public SubscriptionEntity Subscription { get; set; } = null!;

    public Guid GroupMemberId { get; set; }
    public GroupMember GroupMember { get; set; } = null!;

    public decimal Percentage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}