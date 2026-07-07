using System.ComponentModel.DataAnnotations;

namespace SubTrackerPro.Server.DTOs;

public class SubscriptionDto
{
    public Guid     Id              { get; set; }
    [Required] [MaxLength(100)]
    public string   Name            { get; set; } = "";
    [MaxLength(500)]
    public string?  Description     { get; set; }
    [Range(0.01, 999999.99)]
    public decimal  Amount          { get; set; }
    public string   Currency        { get; set; } = "CZK";
    public int      BillingCycle    { get; set; } = 1;
    public DateTime NextBillingDate { get; set; }
    public string   Category        { get; set; } = "Ostatní";
    public string   Color           { get; set; } = "#6366f1";
    public bool     IsActive        { get; set; } = true;
    public DateTime CreatedAt       { get; set; }
}
