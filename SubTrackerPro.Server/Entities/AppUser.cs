namespace SubTrackerPro.Server.Entities;

public class AppUser
{
    public Guid   Id           { get; set; } = Guid.NewGuid();
    public string Username     { get; set; } = "";
    public string Email        { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Plan         { get; set; } = "Pro";
    public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;

    public ICollection<SubscriptionEntity> Subscriptions { get; set; } = new List<SubscriptionEntity>();
}
