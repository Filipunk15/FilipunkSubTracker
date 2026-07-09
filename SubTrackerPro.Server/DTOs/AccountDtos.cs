using System.ComponentModel.DataAnnotations;

namespace SubTrackerPro.Server.DTOs
{
    public class UpdateProfileRequest
    {
        [Required]
        [MaxLength(100)]
        public string DisplayName { get; set; } = "";

        [Required]
        [MaxLength(3)]
        public string PreferredCurrency { get; set; } = "CZK";

        [Range(0, 30)]
        public int NotificationDaysBefore { get; set; } = 7;

        public bool EmailNotificationsEnabled { get; set; } = true;

        public string? Iban { get; set; }
    }

    public class ProfileResponse
    {
        public string DisplayName { get; set; } = "";
        public string Email { get; set; } = "";
        public string PreferredCurrency { get; set; } = "CZK";
        public int NotificationDaysBefore { get; set; } = 7;
        public bool EmailNotificationsEnabled { get; set; } = true;
        public string? Iban { get; set; }
    }
    public class RequestEmailChangeRequest
    {
        [Required]
        [EmailAddress]
        [MaxLength(200)]
        public string NewEmail { get; set; } = "";
    }

    public class ConfirmEmailChangeRequest
    {
        [Required][EmailAddress] public string OldEmail { get; set; } = "";
        [Required][EmailAddress] public string NewEmail { get; set; } = "";
        [Required] public string Token { get; set; } = "";
    }

    public class SetLanguageRequest
    {
        [Required]
        [MaxLength(5)]
        public string Language { get; set; } = "cs";
    }
}
