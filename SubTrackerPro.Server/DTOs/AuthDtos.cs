using System.ComponentModel.DataAnnotations;

namespace SubTrackerPro.Server.DTOs;

public class RegisterRequest
{
    [Required] [MaxLength(100)]
    public string Username { get; set; } = "";

    [Required] [EmailAddress] [MaxLength(200)]
    public string Email { get; set; } = "";

    [Required] [MinLength(6)] [MaxLength(128)]
    public string Password { get; set; } = "";

    public bool AcceptedTerms { get; set; }
}

public class LoginRequest
{
    [Required] [EmailAddress]
    public string Email { get; set; } = "";

    [Required]
    public string Password { get; set; } = "";
}

public class AuthResponse
{
    public string UserId { get; set; } = "";
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string Plan { get; set; } = "";
    public string Token { get; set; } = "";
    public string RefreshToken { get; set; } = "";
    public bool EmailConfirmed { get; set; }
    public bool IsAdmin { get; set; }
}

public class RefreshRequest
{
    [Required] public string RefreshToken { get; set; } = "";
}

public class ErrorResponse
{
    public string Error { get; set; } = "";
    public ErrorResponse(string error) => Error = error;
}

public class ResendConfirmationRequest
{
    [Required][EmailAddress] public string Email { get; set; } = "";
}

public class ConfirmEmailRequest
{
    [Required][EmailAddress] public string Email { get; set; } = "";
    [Required] public string Token { get; set; } = "";
}

public class ConfirmWithPasswordRequest
{
    [Required] public string Password { get; set; } = "";
}
