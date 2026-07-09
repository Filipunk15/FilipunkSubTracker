using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using SubTrackerPro.Server.Data;
using SubTrackerPro.Server.DTOs;
using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Entities.Interfaces;
using SubTrackerPro.Server.Entities.Services;
using SubTrackerPro.Server.Resources;
using SubTrackerPro.Server.Services;
using System.Security.Claims;
using static SubTrackerPro.Server.DTOs.ProfileResponse;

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
    private readonly ILogger<AccountController> _logger;
    private readonly IStringLocalizer<SharedResources> _loc;
    private readonly IQrPaymentService _qrService;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        IEmailService emailService,
        IConfiguration config,
        AppDbContext db,
        ILogger<AccountController> logger,
        IStringLocalizer<SharedResources> loc,
        IQrPaymentService qrService)
    {
        _userManager = userManager;
        _emailService = emailService;
        _config = config;
        _db = db;
        _logger = logger;
        _loc = loc;
        _qrService = qrService;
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

        var (subject, body) = EmailTemplates.PasswordChanged(user.PreferredLanguage, user.DisplayName);
        await _emailService.SendEmailAsync(user.Email!, subject, body);

        return Ok(new { message = _loc["PasswordChangedSuccessServer"] });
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
        user.Iban = string.IsNullOrWhiteSpace(req.Iban) ? null : req.Iban.Trim().ToUpper();

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new ErrorResponse(string.Join(", ", result.Errors.Select(e => e.Description))));

        return Ok(new { message = _loc["ProfileUpdatedServer"], displayName = user.DisplayName });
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
            EmailNotificationsEnabled = user.EmailNotificationsEnabled,
            Iban = user.Iban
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
            return BadRequest(new ErrorResponse(_loc["NewEmailSameAsCurrent"]));

        var existing = await _userManager.FindByEmailAsync(newEmail);
        if (existing != null)
            return Conflict(new ErrorResponse(_loc["EmailUsedByAnotherAccount"]));

        var token = await _userManager.GenerateChangeEmailTokenAsync(user, newEmail);
        var encodedToken = Uri.EscapeDataString(token);
        var confirmLink = $"{_config["ClientUrl"]}/confirm-email-change" +
            $"?oldEmail={Uri.EscapeDataString(user.Email!)}" +
            $"&newEmail={Uri.EscapeDataString(newEmail)}" +
            $"&token={encodedToken}";

        var (subject, body) = EmailTemplates.EmailChange(user.PreferredLanguage, user.DisplayName, confirmLink);
        await _emailService.SendEmailAsync(newEmail, subject, body);

        return Ok(new { message = _loc["EmailChangeLinkSentServer"] });
    }

    [HttpPost("confirm-email-change")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmailChange([FromBody] ConfirmEmailChangeRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(req.OldEmail.ToLower().Trim());
        if (user == null)
            return BadRequest(new ErrorResponse(_loc["InvalidRequest"]));

        var newEmail = req.NewEmail.ToLower().Trim();

        var result = await _userManager.ChangeEmailAsync(user, newEmail, req.Token);
        if (!result.Succeeded)
            return BadRequest(new ErrorResponse(_loc["LinkExpiredOrInvalid"]));

        var setUserNameResult = await _userManager.SetUserNameAsync(user, newEmail);
        if (!setUserNameResult.Succeeded)
            return BadRequest(new ErrorResponse(_loc["EmailChangedUsernameFailed"]));

        var tokens = await _db.RefreshTokens.Where(r => r.UserId == user.Id && r.RevokedAt == null).ToListAsync();
        foreach (var t in tokens) t.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var (subject, body) = EmailTemplates.EmailChanged(user.PreferredLanguage, user.DisplayName, newEmail);
        await _emailService.SendEmailAsync(req.OldEmail, subject, body);

        return Ok(new { message = _loc["EmailChangedSuccessServer"] });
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

    [HttpPost("deactivate")]
    public async Task<IActionResult> DeactivateAccount([FromBody] ConfirmWithPasswordRequest req)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return Unauthorized();

        var passwordValid = await _userManager.CheckPasswordAsync(user, req.Password);
        if (!passwordValid)
            return BadRequest(new ErrorResponse(_loc["WrongPasswordServer"]));

        user.IsDeactivated = true;
        user.DeactivatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        var tokens = await _db.RefreshTokens.Where(r => r.UserId == user.Id && r.RevokedAt == null).ToListAsync();
        foreach (var t in tokens) t.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogWarning("Účet deaktivován: {Email}", user.Email);
        return Ok(new { message = _loc["AccountDeactivatedServer"] });
    }

    [HttpPost("delete-account")]
    public async Task<IActionResult> DeleteAccount([FromBody] ConfirmWithPasswordRequest req)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return Unauthorized();

        var passwordValid = await _userManager.CheckPasswordAsync(user, req.Password);
        if (!passwordValid)
            return BadRequest(new ErrorResponse(_loc["WrongPasswordServer"]));

        await _userManager.DeleteAsync(user);

        _logger.LogWarning("Účet trvale smazán: {Email}", user.Email);
        return Ok(new { message = _loc["AccountDeletedServer"] });
    }

    [HttpGet("2fa/status")]
    public async Task<IActionResult> GetTwoFactorStatus()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return Unauthorized();

        return Ok(new TwoFaStatusResponse { Enabled = user.TwoFactorEnabled });
    }

    [HttpGet("2fa/setup")]
    public async Task<IActionResult> SetupTwoFactor()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return Unauthorized();

        var key = await _userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(key))
        {
            await _userManager.ResetAuthenticatorKeyAsync(user);
            key = await _userManager.GetAuthenticatorKeyAsync(user);
        }

        var otpauthUri = $"otpauth://totp/SubTrackerPro:{Uri.EscapeDataString(user.Email!)}" +
            $"?secret={key}&issuer=SubTrackerPro&digits=6";

        var qrBytes = _qrService.GenerateTotpQrCode(otpauthUri);
        var qrBase64 = $"data:image/png;base64,{Convert.ToBase64String(qrBytes)}";

        return Ok(new Enable2FaResponse
        {
            SharedKey = key!,
            QrCodeBase64 = qrBase64
        });
    }

    [HttpPost("2fa/enable")]
    public async Task<IActionResult> EnableTwoFactor([FromBody] Verify2FaSetupRequest req)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return Unauthorized();

        var isValid = await _userManager.VerifyTwoFactorTokenAsync(
            user, _userManager.Options.Tokens.AuthenticatorTokenProvider, req.Code);

        if (!isValid)
            return BadRequest(new ErrorResponse(_loc["InvalidTwoFactorCode"]));

        await _userManager.SetTwoFactorEnabledAsync(user, true);
        var codes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);

        _logger.LogWarning("2FA zapnuto: {Email}", user.Email);
        return Ok(new RecoveryCodesResponse { RecoveryCodes = codes!.ToList() });
    }

    [HttpPost("2fa/disable")]
    public async Task<IActionResult> DisableTwoFactor([FromBody] ConfirmWithPasswordRequest req)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return Unauthorized();

        var passwordValid = await _userManager.CheckPasswordAsync(user, req.Password);
        if (!passwordValid)
            return BadRequest(new ErrorResponse(_loc["WrongPasswordServer"]));

        await _userManager.SetTwoFactorEnabledAsync(user, false);
        await _userManager.ResetAuthenticatorKeyAsync(user);

        _logger.LogWarning("2FA vypnuto: {Email}", user.Email);
        return Ok();
    }

    [HttpPost("2fa/regenerate-recovery-codes")]
    public async Task<IActionResult> RegenerateRecoveryCodes([FromBody] ConfirmWithPasswordRequest req)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return Unauthorized();

        var passwordValid = await _userManager.CheckPasswordAsync(user, req.Password);
        if (!passwordValid)
            return BadRequest(new ErrorResponse(_loc["WrongPasswordServer"]));

        var codes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        return Ok(new RecoveryCodesResponse { RecoveryCodes = codes!.ToList() });
    }
}