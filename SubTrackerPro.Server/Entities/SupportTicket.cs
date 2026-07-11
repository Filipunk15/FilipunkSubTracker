using SubTrackerPro.Server.Entities;

namespace SubTrackerPro.Server.Entities.Configuration;

public enum TicketCategory { Bug, FeatureRequest }
public enum TicketStatus { New, InProgress, Resolved, Closed }

public class SupportTicket
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? UserId { get; set; }
    public ApplicationUser? User { get; set; }
    public string ContactEmail { get; set; } = "";

    public string Subject { get; set; } = "";
    public string Description { get; set; } = "";
    public TicketCategory Category { get; set; }
    public TicketStatus Status { get; set; } = TicketStatus.New;

    public string? PageUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}