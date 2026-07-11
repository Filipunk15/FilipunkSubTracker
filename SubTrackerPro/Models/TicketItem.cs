namespace SubTrackerPro.Models;

public class TicketItem
{
    public Guid Id { get; set; }
    public string Subject { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public string Status { get; set; } = "";
    public string? PageUrl { get; set; }
    public string ContactEmail { get; set; } = "";
    public string? UserDisplayName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}