namespace SubTrackerPro.Server.DTOs;

public class AdminUserResponse
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Plan { get; set; } = "";
    public bool EmailConfirmed { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsAdmin { get; set; }
    public int SubscriptionCount { get; set; }

    public bool TwoFactorEnabled { get; set; }
}

public class UpdatePlanRequest
{
    public string Plan { get; set; } = "";
}

public class AdminStatsResponse
{
    public int TotalUsers { get; set; }
    public int FreeUsers { get; set; }
    public int ProUsers { get; set; }
    public int ConfirmedEmails { get; set; }
    public int TotalSubscriptions { get; set; }
    public int ActiveSubscriptions { get; set; }
}