using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SubTrackerPro.Server.Data;
using SubTrackerPro.Server.DTOs;
using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Entities.Configuration;
using SubTrackerPro.Server.Entities.Interfaces;
using SubTrackerPro.Server.Entities.Services;
using SubTrackerPro.Server.Services;

namespace SubTrackerPro.Server.Controllers;

[ApiController]
[Route("api/support")]
[AllowAnonymous]
public class SupportController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailService _emailService;
    private readonly ILogger<SupportController> _logger;
    private readonly IGitHubService _gitService;

    public SupportController(AppDbContext db, UserManager<ApplicationUser> userManager, IEmailService emailService, ILogger<SupportController> logger, IGitHubService gitService)
    {
        _db = db;
        _userManager = userManager;
        _emailService = emailService;
        _logger = logger;
        _gitService = gitService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateTicket([FromBody] CreateTicketRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        ApplicationUser? user = null;
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim != null)
            user = await _userManager.FindByIdAsync(userIdClaim);

        var ticket = new SupportTicket
        {
            UserId = user?.Id,
            ContactEmail = req.ContactEmail.Trim().ToLower(),
            Subject = req.Subject.Trim(),
            Description = req.Description.Trim(),
            Category = req.Category,
            PageUrl = req.PageUrl
        };
        _db.SupportTicket.Add(ticket);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Nový tiket #{Id} ({Category}) od {Email}: {Subject}", ticket.Id, ticket.Category, ticket.ContactEmail, ticket.Subject);

        var admins = await _userManager.GetUsersInRoleAsync("Admin");
        var (subject, body) = EmailTemplates.NewTicketNotification(
            "cs", ticket.Subject, ticket.Category.ToString(), ticket.ContactEmail, ticket.Description, ticket.PageUrl);

        foreach (var admin in admins)
        {
            if (!string.IsNullOrEmpty(admin.Email))
                await _emailService.SendEmailAsync(admin.Email, subject, body);
        }

        if (ticket.Category == TicketCategory.Bug)
        {
                await _gitService.CreateIssueAsync(
                $"[Bug] {ticket.Subject}",
                $"**Nahlásil:** {ticket.ContactEmail}\n**Stránka:** {ticket.PageUrl}\n\n{ticket.Description}",
                new List<string> { "bug" });
        }

        return Ok(new { message = "Děkujeme, váš podnět byl odeslán." });
    }
}