using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using SubTrackerPro.Server.Data;
using SubTrackerPro.Server.DTOs;
using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Resources;

namespace SubTrackerPro.Server.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly ILogger<AdminController> _logger;
    private readonly IStringLocalizer<SharedResources> _loc;

    private Guid CurrentUserId =>
    Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public AdminController(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        ILogger<AdminController> logger,
        IStringLocalizer<SharedResources> loc)
    {
        _userManager = userManager;
        _db = db;
        _logger = logger;
        _loc = loc;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _userManager.Users.ToListAsync();
        var result = new List<AdminUserResponse>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var subCount = await _db.Subscriptions.CountAsync(s => s.UserId == user.Id);

            result.Add(new AdminUserResponse
            {
                Id = user.Id.ToString(),
                DisplayName = user.DisplayName,
                Email = user.Email!,
                Plan = user.Plan,
                EmailConfirmed = user.EmailConfirmed,
                CreatedAt = user.CreatedAt,
                IsAdmin = roles.Contains("Admin"),
                SubscriptionCount = subCount,
                TwoFactorEnabled = user.TwoFactorEnabled
            });
        }

        return Ok(result.OrderByDescending(u => u.CreatedAt));
    }

    [HttpPut("users/{id}/plan")]
    public async Task<IActionResult> UpdatePlan(Guid id, [FromBody] UpdatePlanRequest req)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound();

        user.Plan = req.Plan;
        await _userManager.UpdateAsync(user);

        _logger.LogWarning("Admin {AdminId} změnil Plan uživatele {UserId} na {Plan}", CurrentUserId, id, req.Plan);
        return Ok();
    }

    [HttpDelete("users/{id}")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        if (CurrentUserId == id)
            return BadRequest(new ErrorResponse(_loc["CannotDeleteOwnAccount"]));

        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound();

        await _userManager.DeleteAsync(user);
        _logger.LogWarning("Admin {AdminId} smazal uživatele {UserId}", CurrentUserId, id);
        return Ok();
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        var users = await _userManager.Users.ToListAsync();

        var stats = new AdminStatsResponse
        {
            TotalUsers = users.Count,
            FreeUsers = users.Count(u => u.Plan == "Basic"),
            ProUsers = users.Count(u => u.Plan == "Pro"),
            ConfirmedEmails = users.Count(u => u.EmailConfirmed),
            TotalSubscriptions = await _db.Subscriptions.CountAsync(),
            ActiveSubscriptions = await _db.Subscriptions.CountAsync(s => s.IsActive)
        };

        return Ok(stats);
    }

    [HttpGet("logs")]
    public IActionResult GetLogs([FromQuery] int lines = 200)
    {
        var logsDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs");
        if (!Directory.Exists(logsDir))
            return Ok(new List<object>());

        var latestFile = new DirectoryInfo(logsDir)
            .GetFiles("log-*.json")
            .OrderByDescending(f => f.LastWriteTime)
            .FirstOrDefault();

        if (latestFile == null)
            return Ok(new List<object>());

        var allLines = System.IO.File.ReadAllLines(latestFile.FullName);
        var lastLines = allLines.Skip(Math.Max(0, allLines.Length - lines)).Reverse();

        var parsed = lastLines.Select(line =>
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(line);
                var root = doc.RootElement;
                return new
                {
                    Timestamp = (root.TryGetProperty("@t", out var t) ? t.GetString() : "") ?? "",
                    Level = (root.TryGetProperty("@l", out var l) ? l.GetString() : "Information") ?? "Information",
                    Message = (root.TryGetProperty("@m", out var m) ? m.GetString() : line) ?? line
                };
            }
            catch
            {
                return new { Timestamp = "", Level = "Unknown", Message = line };
            }
        }).ToList();

        return Ok(parsed);
    }

    [HttpPost("users/{id}/disable-2fa")]
    public async Task<IActionResult> DisableTwoFactorForUser(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound();

        if (!user.TwoFactorEnabled)
            return BadRequest(new ErrorResponse(_loc["TwoFactorNotEnabledForUser"]));

        await _userManager.SetTwoFactorEnabledAsync(user, false);
        await _userManager.ResetAuthenticatorKeyAsync(user);

        _logger.LogWarning("Admin {AdminId} vypnul 2FA uživateli {UserId}", CurrentUserId, id);
        return Ok();
    }

    [HttpGet("tickets")]
    public async Task<IActionResult> GetTickets()
    {
        var tickets = await _db.SupportTicket
            .Include(t => t.User)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TicketResponse
            {
                Id = t.Id,
                Subject = t.Subject,
                Description = t.Description,
                Category = t.Category.ToString(),
                Status = t.Status.ToString(),
                PageUrl = t.PageUrl,
                ContactEmail = t.ContactEmail,
                UserDisplayName = t.User != null ? t.User.DisplayName : null,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            })
            .ToListAsync();

        return Ok(tickets);
    }

    [HttpPut("tickets/{id}/status")]
    public async Task<IActionResult> UpdateTicketStatus(Guid id, [FromBody] UpdateTicketStatusRequest req)
    {
        var ticket = await _db.SupportTicket.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket == null) return NotFound();

        ticket.Status = req.Status;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok();
    }
}