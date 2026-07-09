using System.ComponentModel.DataAnnotations;

namespace SubTrackerPro.Server.DTOs;

public class InviteShareRequest
{
    [Required] public Guid SubscriptionId { get; set; }
    [Required][EmailAddress] public string InvitedEmail { get; set; } = "";
    [Range(0, 100)] public decimal? CustomPercentage { get; set; }
}

public class RespondToShareRequest
{
    [Required] public bool Accept { get; set; }
}

public class ShareResponse
{
    public Guid Id { get; set; }
    public Guid SubscriptionId { get; set; }
    public string SubscriptionName { get; set; } = "";
    public decimal SubscriptionAmount { get; set; }
    public string Currency { get; set; } = "";
    public string OwnerDisplayName { get; set; } = "";
    public string InvitedEmail { get; set; } = "";
    public string? InvitedDisplayName { get; set; }
    public decimal? CustomPercentage { get; set; }
    public decimal YourShareAmount { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}