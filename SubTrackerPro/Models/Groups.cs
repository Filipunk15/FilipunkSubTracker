namespace SubTrackerPro.Models;

public class GroupSummary
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public bool IsOwner { get; set; }
    public int MemberCount { get; set; }
    public string MyStatus { get; set; } = "";
}

public class GroupDetail
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string OwnerDisplayName { get; set; } = "";
    public Guid OwnerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<GroupMemberInfo> Members { get; set; } = new();
    public List<GroupSubscriptionInfo> Subscriptions { get; set; } = new();
}

public class GroupMemberInfo
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string? DisplayName { get; set; }
    public string Status { get; set; } = "";
}

public class GroupSubscriptionInfo
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";
    public DateTime NextBillingDate { get; set; }
    public string OwnerDisplayName { get; set; } = "";
    public Guid OwnerId { get; set; }
    public List<MemberShareInfo> MemberShares { get; set; } = new();
}

public class MemberShareInfo
{
    public Guid GroupMemberId { get; set; }
    public string Email { get; set; } = "";
    public string? DisplayName { get; set; }
    public decimal Percentage { get; set; }
    public decimal Amount { get; set; }
}