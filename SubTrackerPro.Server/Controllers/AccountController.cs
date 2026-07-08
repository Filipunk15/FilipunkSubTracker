using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubTrackerPro.Server.Data;
using SubTrackerPro.Server.DTOs;
using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Entities.Interfaces;
using SubTrackerPro.Server.Entities.Services;
using System.Security.Claims;

namespace SubTrackerPro.Server.Controllers;

[ApiController]
[Route("api/account")]
[Authorize]
public class AccountController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;
    private readonly AppDbContext _db;

    public AccountController(UserManager<ApplicationUser> userManager, IEmailService emailService, IConfiguration config, AppDbContext db)
    {
        _userManager = userManager;
        _emailService = emailService;
        _config = config;
        _db = db;
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return Unauthorized();

        var result = await _userManager.ChangePasswordAsync(user, req.CurrentPassword, req.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new ErrorResponse(string.Join(", ", result.Errors.Select(e => e.Description))));

        return Ok(new { message = "Heslo bylo úspěšně změněno." });
    }

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return Unauthorized();

        user.DisplayName = req.DisplayName.Trim();
        user.PreferredCurrency = req.PreferredCurrency.Trim().ToUpper();
        user.NotificationDaysBefore = req.NotificationDaysBefore;
        user.EmailNotificationsEnabled = req.EmailNotificationsEnabled;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new ErrorResponse(string.Join(", ", result.Errors.Select(e => e.Description))));

        return Ok(new { message = "Profil byl úspěšně aktualizován.", displayName = user.DisplayName });
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return Unauthorized();

        return Ok(new ProfileResponse
        {
            DisplayName = user.DisplayName,
            Email = user.Email!,
            PreferredCurrency = user.PreferredCurrency,
            NotificationDaysBefore = user.NotificationDaysBefore,
            EmailNotificationsEnabled = user.EmailNotificationsEnabled
        });
    }

    [HttpPost("request-email-change")]
    public async Task<IActionResult> RequestEmailChange([FromBody] RequestEmailChangeRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return Unauthorized();

        var newEmail = req.NewEmail.ToLower().Trim();

        if (string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new ErrorResponse("Nový e-mail je stejný jako současný."));

        var existing = await _userManager.FindByEmailAsync(newEmail);
        if (existing != null)
            return Conflict(new ErrorResponse("Tento e-mail je již použit jiným účtem."));

        var token = await _userManager.GenerateChangeEmailTokenAsync(user, newEmail);
        var encodedToken = Uri.EscapeDataString(token);
        var confirmLink = $"{_config["ClientUrl"]}/confirm-email-change" +
            $"?oldEmail={Uri.EscapeDataString(user.Email!)}" +
            $"&newEmail={Uri.EscapeDataString(newEmail)}" +
            $"&token={encodedToken}";

        var (subject, body) = EmailTemplates.EmailChange(user.PreferredLanguage, user.DisplayName, confirmLink);
        await _emailService.SendEmailAsync(newEmail, subject, body);

        return Ok(new { message = "Na novou e-mailovou adresu byl odeslán ověřovací odkaz." });
    }

    [HttpPost("confirm-email-change")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmailChange([FromBody] ConfirmEmailChangeRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(req.OldEmail.ToLower().Trim());
        if (user == null)
            return BadRequest(new ErrorResponse("Neplatný požadavek."));

        var newEmail = req.NewEmail.ToLower().Trim();

        var result = await _userManager.ChangeEmailAsync(user, newEmail, req.Token);
        if (!result.Succeeded)
            return BadRequest(new ErrorResponse("Odkaz je neplatný nebo vypršel."));

        // ChangeEmailAsync mění jen Email, ne UserName – musíme je sladit ručně
        var setUserNameResult = await _userManager.SetUserNameAsync(user, newEmail);
        if (!setUserNameResult.Succeeded)
            return BadRequest(new ErrorResponse("E-mail byl změněn, ale nepodařilo se aktualizovat přihlašovací jméno."));

        var tokens = await _db.RefreshTokens.Where(r => r.UserId == user.Id && r.RevokedAt == null).ToListAsync();
        foreach (var t in tokens) t.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(new { message = "E-mailová adresa byla úspěšně změněna." });
    }

    [HttpPost("language")]
    public async Task<IActionResult> SetLanguage([FromBody] SetLanguageRequest req)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
            return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return Unauthorized();

        user.PreferredLanguage = req.Language;
        await _userManager.UpdateAsync(user);

        return Ok();
    }


    [HttpGet("sessions")]
    public async Task<IActionResult> GetSessions([FromQuery] string? currentRefreshToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null || !Guid.TryParse(userId, out var uid))
            return Unauthorized();

        var sessions = await _db.RefreshTokens
            .Where(r => r.UserId == uid && r.RevokedAt == null && r.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new SessionResponse
            {
                Id = r.Id,
                CreatedAt = r.CreatedAt,
                ExpiresAt = r.ExpiresAt,
                IpAddress = r.IpAddress,
                UserAgent = r.UserAgent,
                IsCurrent = r.Token == currentRefreshToken
            })
            .ToListAsync();

        return Ok(sessions);
    }

    [HttpDelete("sessions/{id}")]
    public async Task<IActionResult> RevokeSession(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null || !Guid.TryParse(userId, out var uid))
            return Unauthorized();

        var session = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.Id == id && r.UserId == uid);
        if (session == null)
            return NotFound();

        session.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok();
    }

    [HttpPost("sessions/revoke-all")]
    public async Task<IActionResult> RevokeAllSessions([FromQuery] string? exceptRefreshToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null || !Guid.TryParse(userId, out var uid))
            return Unauthorized();

        var tokens = await _db.RefreshTokens
            .Where(r => r.UserId == uid && r.RevokedAt == null && r.Token != exceptRefreshToken)
            .ToListAsync();

        foreach (var t in tokens) t.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(new { revokedCount = tokens.Count });
    }

}