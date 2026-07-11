using SubTrackerPro.Server.Entities;

namespace SubTrackerPro.Server.Entities;

public enum GroupMemberStatus { Pending, Accepted, Declined }

public class GroupMember
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public Guid? UserId { get; set; }
    public ApplicationUser? User { get; set; }
    public string InvitedEmail { get; set; } = "";

    public GroupMemberStatus Status { get; set; } = GroupMemberStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }
}