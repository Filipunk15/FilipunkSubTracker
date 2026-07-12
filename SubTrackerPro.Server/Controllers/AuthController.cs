using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Localization;
using SubTrackerPro.Server.Data;
using SubTrackerPro.Server.DTOs;
using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Entities.Interfaces;
using SubTrackerPro.Server.Entities.Services;
using SubTrackerPro.Server.Resources;
using SubTrackerPro.Server.Services;

namespace SubTrackerPro.Server.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController : ControllerBase
{
    private readonly JwtService _jwt;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;
    private readonly AppDbContext _db;
    private readonly ILogger<AuthController> _logger;
    private readonly IStringLocalizer<SharedResources> _loc;
    private readonly IMemoryCache _cache;

    public AuthController(
        JwtService jwt,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IEmailService emailService,
        IConfiguration config,
        AppDbContext db,
        ILogger<AuthController> logger,
        IStringLocalizer<SharedResources> loc,
        IMemoryCache cache)
    {
        _jwt = jwt;
        _userManager = userManager;
        _signInManager = signInManager;
        _emailService = emailService;
        _config = config;
        _db = db;
        _logger = logger;
        _loc = loc;
        _cache = cache;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!req.AcceptedTerms)
            return BadRequest(new ErrorResponse(_loc["MustAcceptTerms"]));

        if (await _userManager.FindByEmailAsync(req.Email.ToLower()) != null)
            return Conflict(new ErrorResponse(_loc["EmailAlreadyRegistered"]));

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
            return BadRequest(new ErrorResponse(_loc["UserCreationError"] + " " + string.Join(", ", result.Errors.Select(e => e.Description))));

        var confirmToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedConfirmToken = Uri.EscapeDataString(confirmToken);
        var confirmLink = $"{_config["ClientUrl"]}/confirm-email?email={Uri.EscapeDataString(user.Email!)}&token={encodedConfirmToken}";

        var (subject, body) = EmailTemplates.EmailConfirmation(user.PreferredLanguage, user.DisplayName, confirmLink);
        await _emailService.SendEmailAsync(user.Email!, subject, body);

        var (welcomeSubject, welcomeBody) = EmailTemplates.Welcome(user.PreferredLanguage, user.DisplayName);
        await _emailService.SendEmailAsync(user.Email!, welcomeSubject, welcomeBody);

        _logger.LogInformation("Nová registrace: {Email}", user.Email);
        return Ok(await BuildResponseAsync(user));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(req.Email.ToLower().Trim());
        if (user == null)
        {
            _logger.LogWarning("Neúspěšný pokus o přihlášení: {Email}", req.Email);
            return Unauthorized(new ErrorResponse(_loc["InvalidCredentials"]));
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, req.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            _logger.LogWarning("Neúspěšný pokus o přihlášení: {Email}", req.Email);
            return Unauthorized(new ErrorResponse(_loc["InvalidCredentials"]));
        }

        if (user.IsDeactivated)
        {
            user.IsDeactivated = false;
            user.DeactivatedAt = null;
            await _userManager.UpdateAsync(user);
        }

        if (user.TwoFactorEnabled)
        {
            var twoFactorToken = Guid.NewGuid().ToString();
            _cache.Set($"2fa_{twoFactorToken}", user.Id, TimeSpan.FromMinutes(5));
            return Ok(new { requiresTwoFactor = true, twoFactorToken });
        }

        _logger.LogInformation("Přihlášení: {Email}", user.Email);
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
            return Unauthorized(new ErrorResponse(_loc["InvalidRefreshToken"]));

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
            return Ok(new { message = _loc["ForgotPasswordResponse"] });

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = Uri.EscapeDataString(token);
        var clientUrl = _config["ClientUrl"];
        var resetLink = $"{clientUrl}/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={encodedToken}";

        var (subject, body) = EmailTemplates.PasswordReset(user.PreferredLanguage, user.DisplayName, resetLink);
        await _emailService.SendEmailAsync(user.Email!, subject, body);

        return Ok(new { message = _loc["ForgotPasswordResponse"] });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(req.Email.ToLower().Trim());
        if (user == null)
            return BadRequest(new ErrorResponse(_loc["InvalidRequest"]));

        var result = await _userManager.ResetPasswordAsync(user, req.Token, req.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new ErrorResponse(string.Join(", ", result.Errors.Select(e => e.Description))));

        return Ok(new { message = _loc["PasswordChangedSuccessServer"] });
    }

    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(req.Email.ToLower().Trim());
        if (user == null)
            return BadRequest(new ErrorResponse(_loc["InvalidRequest"]));

        if (user.EmailConfirmed)
            return Ok(new { message = _loc["EmailAlreadyConfirmed"] });

        var result = await _userManager.ConfirmEmailAsync(user, req.Token);
        if (!result.Succeeded)
            return BadRequest(new ErrorResponse(_loc["LinkExpiredOrInvalid"]));

        return Ok(new { message = _loc["EmailConfirmedSuccessServer"] });
    }

    [HttpPost("resend-confirmation")]
    public async Task<IActionResult> ResendConfirmation([FromBody] ResendConfirmationRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(req.Email.ToLower().Trim());

        if (user == null || user.EmailConfirmed)
            return Ok(new { message = _loc["ResendConfirmationResponse"] });

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = Uri.EscapeDataString(token);
        var confirmLink = $"{_config["ClientUrl"]}/confirm-email?email={Uri.EscapeDataString(user.Email!)}&token={encodedToken}";

        var (subject, body) = EmailTemplates.EmailConfirmation(user.PreferredLanguage, user.DisplayName, confirmLink);
        await _emailService.SendEmailAsync(user.Email!, subject, body);

        return Ok(new { message = _loc["ResendConfirmationResponse"] });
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

    [HttpPost("verify-2fa")]
    public async Task<IActionResult> VerifyTwoFactor([FromBody] Verify2FaLoginRequest req)
    {
        if (!_cache.TryGetValue($"2fa_{req.TwoFactorToken}", out Guid userId))
            return Unauthorized(new ErrorResponse(_loc["TwoFactorSessionExpired"]));

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
            return Unauthorized(new ErrorResponse(_loc["TwoFactorSessionExpired"]));

        bool isValid;
        if (req.IsRecoveryCode)
        {
            var result = await _userManager.RedeemTwoFactorRecoveryCodeAsync(user, req.Code);
            isValid = result.Succeeded;
        }
        else
        {
            isValid = await _userManager.VerifyTwoFactorTokenAsync(
                user, _userManager.Options.Tokens.AuthenticatorTokenProvider, req.Code);
        }

        if (!isValid)
            return Unauthorized(new ErrorResponse(_loc["InvalidTwoFactorCode"]));

        _cache.Remove($"2fa_{req.TwoFactorToken}");

        if (user.IsDeactivated)
        {
            user.IsDeactivated = false;
            user.DeactivatedAt = null;
            await _userManager.UpdateAsync(user);
        }

        _logger.LogInformation("Přihlášení (2FA): {Email}", user.Email);
        return Ok(await BuildResponseAsync(user));
    }

    private async Task<AuthResponse> BuildResponseAsync(ApplicationUser user)
    {
        var currentUserAgent = Request.Headers.UserAgent.ToString();
        var currentIp = HttpContext.Connection.RemoteIpAddress?.ToString();

        var isKnownDevice = await _db.RefreshTokens
            .AnyAsync(r => r.UserId == user.Id && r.UserAgent == currentUserAgent);

        var refreshToken = new RefreshToken
        {
            Token = _jwt.GenerateRefreshToken(),
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            IpAddress = currentIp,
            UserAgent = currentUserAgent
        };
        _db.RefreshTokens.Add(refreshToken);
        await _db.SaveChangesAsync();

        if (!isKnownDevice)
        {
            var (subject, body) = EmailTemplates.NewDeviceLogin(user.PreferredLanguage, user.DisplayName, currentIp, currentUserAgent);
            await _emailService.SendEmailAsync(user.Email!, subject, body);
            _logger.LogWarning("Přihlášení z nového zařízení: {Email} ({UserAgent})", user.Email, currentUserAgent);
        }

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