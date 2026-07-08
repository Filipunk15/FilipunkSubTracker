namespace SubTrackerPro.Server.DTOs
{
    public class SessionResponse
    {
        public Guid Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
        public bool IsCurrent { get; set; }
    }
}
