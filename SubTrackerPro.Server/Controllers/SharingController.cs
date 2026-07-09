using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using SubTrackerPro.Server.Data;
using SubTrackerPro.Server.DTOs;
using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Entities.Configuration;
using SubTrackerPro.Server.Entities.Interfaces;
using SubTrackerPro.Server.Entities.Services;
using SubTrackerPro.Server.Resources;
using SubTrackerPro.Server.Services;

namespace SubTrackerPro.Server.Controllers;

[ApiController]
[Route("api/sharing")]
[Authorize]
public class SharingController : ControllerBase
{
    private const int MaxActiveShares = 3;

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;
    private readonly IQrPaymentService _qrService;
    private readonly ILogger<SharingController> _logger;
    private readonly IStringLocalizer<SharedResources> _loc;

    public SharingController(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        IEmailService emailService,
        IConfiguration config,
        IQrPaymentService qrService,
        ILogger<SharingController> logger,
        IStringLocalizer<SharedResources> loc)
    {
        _db = db;
        _userManager = userManager;
        _emailService = emailService;
        _config = config;
        _qrService = qrService;
        _logger = logger;
        _loc = loc;
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("invite")]
    public async Task<IActionResult> Invite([FromBody] InviteShareRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var subscription = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.Id == req.SubscriptionId && s.UserId == CurrentUserId);
        if (subscription == null)
            return NotFound(new ErrorResponse(_loc["SubscriptionNotFound"]));

        var invitedEmail = req.InvitedEmail.ToLower().Trim();
        var owner = await _userManager.FindByIdAsync(CurrentUserId.ToString());

        if (string.Equals(owner!.Email, invitedEmail, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new ErrorResponse(_loc["CannotInviteYourself"]));

        var alreadyShared = await _db.SubscriptionShares.AnyAsync(s =>
            s.SubscriptionId == req.SubscriptionId &&
            s.InvitedEmail == invitedEmail &&
            s.Status != ShareStatus.Declined);
        if (alreadyShared)
            return Conflict(new ErrorResponse(_loc["UserAlreadyInvited"]));

        var activeSharesCount = await _db.SubscriptionShares
            .Include(s => s.Subscription)
            .CountAsync(s => s.Subscription.UserId == CurrentUserId && s.Status == ShareStatus.Accepted);
        if (activeSharesCount >= MaxActiveShares)
            return BadRequest(new ErrorResponse(string.Format(_loc["ShareLimitReached"], MaxActiveShares)));

        var invitedUser = await _userManager.FindByEmailAsync(invitedEmail);

        var share = new SubscriptionShare
        {
            SubscriptionId = req.SubscriptionId,
            InvitedEmail = invitedEmail,
            InvitedUserId = invitedUser?.Id,
            CustomPercentage = req.CustomPercentage
        };
        _db.SubscriptionShares.Add(share);
        await _db.SaveChangesAsync();

        var lang = invitedUser?.PreferredLanguage ?? "cs";
        var clientUrl = _config["ClientUrl"];
        var link = invitedUser != null
            ? $"{clientUrl}/shared"
            : $"{clientUrl}/register?email={Uri.EscapeDataString(invitedEmail)}";

        var (subject, body) = EmailTemplates.ShareInvite(lang, owner.DisplayName, subscription.Name, link);
        await _emailService.SendEmailAsync(invitedEmail, subject, body);

        _logger.LogInformation("Pozvánka ke sdílení: {Owner} -> {Invited}", owner.Email, invitedEmail);
        return Ok(new { message = _loc["InviteSentServer"] });
    }

    [HttpGet("received")]
    public async Task<IActionResult> GetReceived()
    {
        var user = await _userManager.FindByIdAsync(CurrentUserId.ToString());
        var shares = await _db.SubscriptionShares
            .Include(s => s.Subscription).ThenInclude(sub => sub.User)
            .Where(s => s.InvitedUserId == CurrentUserId || s.InvitedEmail == user!.Email)
            .ToListAsync();

        var result = await BuildShareResponsesAsync(shares);
        return Ok(result);
    }

    [HttpGet("sent")]
    public async Task<IActionResult> GetSent()
    {
        var shares = await _db.SubscriptionShares
            .Include(s => s.Subscription).ThenInclude(sub => sub.User)
            .Include(s => s.InvitedUser)
            .Where(s => s.Subscription.UserId == CurrentUserId)
            .ToListAsync();

        var result = await BuildShareResponsesAsync(shares);
        return Ok(result);
    }

    [HttpPost("{id}/respond")]
    public async Task<IActionResult> Respond(Guid id, [FromBody] RespondToShareRequest req)
    {
        var user = await _userManager.FindByIdAsync(CurrentUserId.ToString());
        var share = await _db.SubscriptionShares.FirstOrDefaultAsync(s =>
            s.Id == id && (s.InvitedUserId == CurrentUserId || s.InvitedEmail == user!.Email));

        if (share == null)
            return NotFound();

        if (share.Status != ShareStatus.Pending)
            return BadRequest(new ErrorResponse(_loc["InviteAlreadyAnswered"]));

        share.InvitedUserId ??= CurrentUserId;
        share.Status = req.Accept ? ShareStatus.Accepted : ShareStatus.Declined;
        share.RespondedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var share = await _db.SubscriptionShares
            .Include(s => s.Subscription)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (share == null)
            return NotFound();

        var isOwner = share.Subscription.UserId == CurrentUserId;
        var isInvited = share.InvitedUserId == CurrentUserId;
        if (!isOwner && !isInvited)
            return Forbid();

        _db.SubscriptionShares.Remove(share);
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpGet("{id}/qr")]
    public async Task<IActionResult> GetPaymentQr(Guid id)
    {
        var share = await _db.SubscriptionShares
            .Include(s => s.Subscription).ThenInclude(sub => sub.User)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (share == null) return NotFound();

        var isInvited = share.InvitedUserId == CurrentUserId;
        if (!isInvited || share.Status != ShareStatus.Accepted)
            return Forbid();

        var owner = share.Subscription.User;
        if (string.IsNullOrWhiteSpace(owner.Iban))
            return BadRequest(new ErrorResponse(_loc["OwnerNoBankAccountServer"]));

        var sub = share.Subscription;
        var participantCount = await _db.SubscriptionShares
            .CountAsync(s => s.SubscriptionId == sub.Id && s.Status == ShareStatus.Accepted) + 1;

        var amount = share.CustomPercentage.HasValue
            ? sub.Amount * (share.CustomPercentage.Value / 100)
            : sub.Amount / participantCount;

        var qrBytes = _qrService.GeneratePaymentQrCode(owner.Iban, amount, sub.Currency, sub.Name);
        return File(qrBytes, "image/png");
    }

    private async Task<List<ShareResponse>> BuildShareResponsesAsync(List<SubscriptionShare> shares)
    {
        var result = new List<ShareResponse>();

        foreach (var group in shares.GroupBy(s => s.SubscriptionId))
        {
            var acceptedInGroup = group.Where(s => s.Status == ShareStatus.Accepted).ToList();
            var hasCustom = acceptedInGroup.Any(s => s.CustomPercentage.HasValue);
            var participantCount = acceptedInGroup.Count + 1; // + vlastník

            foreach (var share in group)
            {
                var sub = share.Subscription;
                decimal shareAmount;

                if (share.Status != ShareStatus.Accepted)
                {
                    shareAmount = hasCustom && share.CustomPercentage.HasValue
                        ? sub.Amount * (share.CustomPercentage.Value / 100)
                        : sub.Amount / (group.Count(s => s.Status != ShareStatus.Declined) + 1);
                }
                else if (hasCustom)
                {
                    shareAmount = share.CustomPercentage.HasValue
                        ? sub.Amount * (share.CustomPercentage.Value / 100)
                        : 0;
                }
                else
                {
                    shareAmount = sub.Amount / participantCount;
                }

                result.Add(new ShareResponse
                {
                    Id = share.Id,
                    SubscriptionId = sub.Id,
                    SubscriptionName = sub.Name,
                    SubscriptionAmount = sub.Amount,
                    Currency = sub.Currency,
                    OwnerDisplayName = sub.User.DisplayName,
                    InvitedEmail = share.InvitedEmail,
                    InvitedDisplayName = share.InvitedUser?.DisplayName,
                    CustomPercentage = share.CustomPercentage,
                    YourShareAmount = shareAmount,
                    Status = share.Status.ToString(),
                    CreatedAt = share.CreatedAt
                });
            }
        }

        return result;
    }
}