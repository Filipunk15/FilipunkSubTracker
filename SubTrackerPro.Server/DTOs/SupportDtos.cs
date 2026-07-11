using System.ComponentModel.DataAnnotations;
using SubTrackerPro.Server.Entities.Configuration;

namespace SubTrackerPro.Server.DTOs;

public class CreateTicketRequest
{
    [Required][MaxLength(150)] public string Subject { get; set; } = "";
    [Required][MaxLength(3000)] public string Description { get; set; } = "";
    [Required] public TicketCategory Category { get; set; }
    [Required][EmailAddress] public string ContactEmail { get; set; } = "";
    public string? PageUrl { get; set; }
}

public class UpdateTicketStatusRequest
{
    [Required] public TicketStatus Status { get; set; }
}

public class TicketResponse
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