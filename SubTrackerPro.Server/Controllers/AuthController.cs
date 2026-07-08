using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubTrackerPro.Server.Data;
using SubTrackerPro.Server.DTOs;
using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Entities.Interfaces;
using SubTrackerPro.Server.Entities.Services;
using SubTrackerPro.Server.Services;

namespace SubTrackerPro.Server.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly JwtService _jwt;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;
    private readonly AppDbContext _db;

    public AuthController(
        JwtService jwt,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IEmailService emailService,
        IConfiguration config,
        AppDbContext db)
    {
        _jwt = jwt;
        _userManager = userManager;
        _signInManager = signInManager;
        _emailService = emailService;
        _config = config;
        _db = db;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!req.AcceptedTerms)
            return BadRequest(new ErrorResponse("Pro registraci musíte souhlasit s podmínkami použití."));

        if (await _userManager.FindByEmailAsync(req.Email.ToLower()) != null)
            return Conflict(new ErrorResponse("Tento e-mail je již registrován."));

        var user = new ApplicationUser
        {
            DisplayName = req.Username.Trim(),
            UserName = req.Email.ToLower().Trim(),
            Email = req.Email.ToLower().Trim(),
            TermsAcceptedAt = DateTime.UtcNow,
            TermsVersion = "1.0"
        };

        var result = await _userManager.CreateAsync(user, req.Password);
        if (!result.Succeeded)
            return BadRequest(new ErrorResponse("Chyba při vytváření uživatele." + string.Join(", ", result.Errors.Select(e => e.Description))));

        var confirmToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedConfirmToken = Uri.EscapeDataString(confirmToken);
        var confirmLink = $"{_config["ClientUrl"]}/confirm-email?email={Uri.EscapeDataString(user.Email!)}&token={encodedConfirmToken}";

        var (subject, body) = EmailTemplates.EmailConfirmation(user.PreferredLanguage, user.DisplayName, confirmLink);
        await _emailService.SendEmailAsync(user.Email!, subject, body);

        return Ok(await BuildResponseAsync(user));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(req.Email.ToLower().Trim());
        if (user == null)
            return Unauthorized(new ErrorResponse("Nesprávný e-mail nebo heslo."));

        var result = await _signInManager.CheckPasswordSignInAsync(user, req.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
            return Unauthorized(new ErrorResponse("Nesprávný e-mail nebo heslo."));


        return Ok(await BuildResponseAsync(user));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest req)
    {
        var storedToken = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.Token == req.RefreshToken);
        if (storedToken != null)
        {
            storedToken.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        return Ok();
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest req)
    {
        var storedToken = await _db.RefreshTokens
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Token == req.RefreshToken);

        if (storedToken == null || !storedToken.IsActive)
            return Unauthorized(new ErrorResponse("Neplatný nebo vypršelý refresh token."));

        storedToken.RevokedAt = DateTime.UtcNow;

        var newRefreshToken = new RefreshToken
        {
            Token = _jwt.GenerateRefreshToken(),
            UserId = storedToken.UserId,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()
        };
        _db.RefreshTokens.Add(newRefreshToken);
        await _db.SaveChangesAsync();

        var roles = await _userManager.GetRolesAsync(storedToken.User);

        return Ok(new
        {
            token = _jwt.GenerateToken(storedToken.User, roles),
            refreshToken = newRefreshToken.Token,
            isAdmin = roles.Contains("Admin")
        });
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(req.Email.ToLower().Trim());
        if (user == null)
            return Ok(new { message = "Pokud účet existuje, byl odeslán e-mail s odkazem na reset hesla." });

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = Uri.EscapeDataString(token);
        var clientUrl = _config["ClientUrl"];
        var resetLink = $"{clientUrl}/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={encodedToken}";

        var (subject, body) = EmailTemplates.PasswordReset(user.PreferredLanguage, user.DisplayName, resetLink);
        await _emailService.SendEmailAsync(user.Email!, subject, body);

        return Ok(new { message = "Pokud účet existuje, byl odeslán e-mail s odkazem na reset hesla." });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(req.Email.ToLower().Trim());
        if (user == null)
            return BadRequest(new ErrorResponse("Neplatný požadavek."));

        var result = await _userManager.ResetPasswordAsync(user, req.Token, req.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new ErrorResponse(string.Join(", ", result.Errors.Select(e => e.Description))));

        return Ok(new { message = "Heslo bylo úspěšně změněno." });
    }

    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(req.Email.ToLower().Trim());
        if (user == null)
            return BadRequest(new ErrorResponse("Neplatný požadavek."));

        if (user.EmailConfirmed)
            return Ok(new { message = "E-mail už byl potvrzen." });

        var result = await _userManager.ConfirmEmailAsync(user, req.Token);
        if (!result.Succeeded)
            return BadRequest(new ErrorResponse("Odkaz je neplatný nebo vypršel."));

        return Ok(new { message = "E-mail byl úspěšně potvrzen." });
    }

    [HttpPost("resend-confirmation")]
    public async Task<IActionResult> ResendConfirmation([FromBody] ResendConfirmationRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(req.Email.ToLower().Trim());
        
        if (user == null || user.EmailConfirmed)
            return Ok(new { message = "Pokud účet existuje a e-mail není potvrzený, byl odeslán nový odkaz." });

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = Uri.EscapeDataString(token);
        var confirmLink = $"{_config["ClientUrl"]}/confirm-email?email={Uri.EscapeDataString(user.Email!)}&token={encodedToken}";

        var (subject, body) = EmailTemplates.EmailConfirmation(user.PreferredLanguage, user.DisplayName, confirmLink);
        await _emailService.SendEmailAsync(user.Email!, subject, body);

        return Ok(new { message = "Pokud účet existuje a e-mail není potvrzený, byl odeslán nový odkaz." });
    }

    [HttpGet("export-data")]
    public async Task<IActionResult> ExportData()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null || !Guid.TryParse(userId, out var uid))
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return Unauthorized();

        var subscriptions = await _db.Subscriptions
            .Where(s => s.UserId == uid)
            .Select(s => new
            {
                s.Name,
                s.Description,
                s.Amount,
                s.Currency,
                s.BillingCycle,
                s.NextBillingDate,
                s.Category,
                s.IsActive,
                s.CreatedAt
            })
            .ToListAsync();

        var export = new
        {
            Profile = new
            {
                user.DisplayName,
                user.Email,
                user.Plan,
                user.PreferredCurrency,
                user.PreferredLanguage,
                user.NotificationDaysBefore,
                user.EmailNotificationsEnabled,
                user.CreatedAt,
                TermsAcceptedAt = user.TermsAcceptedAt,
                TermsVersion = user.TermsVersion
            },
            Subscriptions = subscriptions,
            ExportedAt = DateTime.UtcNow
        };

        var json = System.Text.Json.JsonSerializer.Serialize(export, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);

        return File(bytes, "application/json", $"subtrackerpro-data-{DateTime.UtcNow:yyyyMMdd}.json");
    }


    private async Task<AuthResponse> BuildResponseAsync(ApplicationUser user)
    {
        var refreshToken = new RefreshToken
        {
            Token = _jwt.GenerateRefreshToken(),
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()
        };
        _db.RefreshTokens.Add(refreshToken);
        await _db.SaveChangesAsync();

        var roles = await _userManager.GetRolesAsync(user);

        return new AuthResponse
        {
            UserId = user.Id.ToString(),
            Username = user.DisplayName,
            Email = user.Email!,
            Plan = user.Plan,
            Token = _jwt.GenerateToken(user, roles),
            RefreshToken = refreshToken.Token,
            EmailConfirmed = user.EmailConfirmed,
            IsAdmin = roles.Contains("Admin")
        };
    }
}
