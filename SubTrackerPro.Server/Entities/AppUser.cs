using Microsoft.AspNetCore.Identity;
using SubTrackerPro.Server.Entities.Configuration;

namespace SubTrackerPro.Server.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    public string Plan { get; set; } = "Basic";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string DisplayName { get; set; } = "";

    public string PreferredCurrency { get; set; } = "CZK";
    public int NotificationDaysBefore { get; set; } = 7;
    public bool EmailNotificationsEnabled { get; set; } = true;
    public string PreferredLanguage { get; set; } = "cs";
    public DateTime? TermsAcceptedAt { get; set; }
    public string? TermsVersion { get; set; }
    public bool IsDeactivated { get; set; }
    public DateTime? DeactivatedAt { get; set; }

    public string? Iban { get; set; }

    public ICollection<SubscriptionEntity> Subscriptions { get; set; } = new List<SubscriptionEntity>();
}
