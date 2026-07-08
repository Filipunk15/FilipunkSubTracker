namespace SubTrackerPro.Models;

public class AppUser
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Plan { get; set; } = "Basic";

    public string Initials => Username.Length >= 2
        ? $"{Username[0]}{Username[1]}".ToUpper()
        : Username.ToUpper();
}

public class UserSession
{
    public string UserId { get; set; } = "";
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string Plan { get; set; } = "Basic";
    public bool EmailConfirmed { get; set; } = false;
    public DateTime ExpiresAt { get; set; }
    public bool IsValid => ExpiresAt > DateTime.UtcNow;
    public bool IsAdmin { get; set; }
}
