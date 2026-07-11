namespace SubTrackerPro.Server.Entities.Configuration;

public class SubscriptionEntity
{
    public Guid     Id              { get; set; } = Guid.NewGuid();
    public Guid     UserId          { get; set; }
    public ApplicationUser  User            { get; set; } = null!;
    public string   Name            { get; set; } = "";
    public string?  Description     { get; set; }
    public decimal  Amount          { get; set; }
    public string   Currency        { get; set; } = "CZK";
    public int      BillingCycle    { get; set; } = 1; // 0=Weekly 1=Monthly 2=Yearly
    public DateTime NextBillingDate { get; set; }
    public string   Category        { get; set; } = "Ostatní";
    public string   Color           { get; set; } = "#6366f1";
    public bool     IsActive        { get; set; } = true;
    public Guid? GroupId { get; set; }
    public Group? Group { get; set; }
    public DateTime CreatedAt       { get; set; } = DateTime.UtcNow;
}
