using System.ComponentModel.DataAnnotations;

namespace SubTrackerPro.Server.DTOs
{
    public class ForgotPasswordRequest
    {
        [Required][EmailAddress] public string Email { get; set; } = "";
    }
}
