namespace SubTrackerPro.Models;

public class GroupSharedSubscription
{
    public Guid SubscriptionId { get; set; }
    public string SubscriptionName { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";
    public DateTime NextBillingDate { get; set; }
    public string Color { get; set; } = "";
    public Guid GroupId { get; set; }
    public string GroupName { get; set; } = "";
    public decimal Percentage { get; set; }
}