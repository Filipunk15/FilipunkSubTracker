using System.ComponentModel.DataAnnotations;

namespace SubTrackerPro.Server.DTOs;

public class CreateGroupRequest
{
    [Required][MaxLength(100)] public string Name { get; set; } = "";
}

public class InviteToGroupRequest
{
    [Required][EmailAddress] public string Email { get; set; } = "";
}

public class RespondToGroupInviteRequest
{
    [Required] public bool Accept { get; set; }
}

public class AssignSubscriptionToGroupRequest
{
    [Required] public Guid GroupId { get; set; }
}

public class UpdateMemberSharesRequest
{
    [Required] public List<MemberShareEntry> Shares { get; set; } = new();
}

public class MemberShareEntry
{
    [Required] public Guid GroupMemberId { get; set; }
    [Required] public decimal Percentage { get; set; }
}

public class GroupResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string OwnerDisplayName { get; set; } = "";
    public Guid OwnerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<GroupMemberResponse> Members { get; set; } = new();
    public List<GroupSubscriptionResponse> Subscriptions { get; set; } = new();
}

public class GroupMemberResponse
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string? DisplayName { get; set; }
    public string Status { get; set; } = "";
}

public class GroupSubscriptionResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";
    public DateTime NextBillingDate { get; set; }
    public string OwnerDisplayName { get; set; } = "";
    public Guid OwnerId { get; set; }
    public List<MemberShareResponse> MemberShares { get; set; } = new();
}

public class MemberShareResponse
{
    public Guid GroupMemberId { get; set; }
    public string Email { get; set; } = "";
    public string? DisplayName { get; set; }
    public decimal Percentage { get; set; }
    public decimal Amount { get; set; }
}