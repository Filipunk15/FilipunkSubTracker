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

namespace SubTrackerPro.Server.Controllers;

[ApiController]
[Route("api/groups")]
[Authorize]
public class GroupsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;
    private readonly ILogger<GroupsController> _logger;
    private readonly IStringLocalizer<SharedResources> _loc;

    public GroupsController(AppDbContext db, UserManager<ApplicationUser> userManager, IEmailService emailService, IConfiguration config, ILogger<GroupsController> logger, IStringLocalizer<SharedResources> loc)
    {
        _db = db;
        _userManager = userManager;
        _emailService = emailService;
        _config = config;
        _logger = logger;
        _loc = loc;
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    public async Task<IActionResult> CreateGroup([FromBody] CreateGroupRequest req)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var group = new Group { OwnerId = CurrentUserId, Name = req.Name.Trim() };
        _db.Groups.Add(group);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Vytvořena skupina {GroupId}: {Name}", group.Id, group.Name);
        return Ok(new { id = group.Id });
    }

    [HttpGet]
    public async Task<IActionResult> GetMyGroups()
    {
        var user = await _userManager.FindByIdAsync(CurrentUserId.ToString());

        var groups = await _db.Groups
            .Where(g => g.OwnerId == CurrentUserId ||
                        g.Members.Any(m => m.UserId == CurrentUserId || m.InvitedEmail == user!.Email))
            .ToListAsync();

        var result = new List<object>();
        foreach (var g in groups)
        {
            var memberCount = await _db.GroupMembers.CountAsync(m => m.GroupId == g.Id && m.Status == GroupMemberStatus.Accepted);
            var isOwner = g.OwnerId == CurrentUserId;

            string myStatus;
            if (isOwner)
            {
                myStatus = "Owner";
            }
            else
            {
                var myMembership = await _db.GroupMembers
                    .FirstOrDefaultAsync(m => m.GroupId == g.Id && (m.UserId == CurrentUserId || m.InvitedEmail == user!.Email));
                myStatus = myMembership?.Status.ToString() ?? "Unknown";
            }

            result.Add(new { id = g.Id, name = g.Name, isOwner, memberCount, myStatus });
        }

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetGroupDetail(Guid id)
    {
        var group = await _db.Groups
            .Include(g => g.Owner)
            .Include(g => g.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (group == null) return NotFound();

        var user = await _userManager.FindByIdAsync(CurrentUserId.ToString());
        var isMember = group.OwnerId == CurrentUserId ||
                        group.Members.Any(m => m.UserId == CurrentUserId || m.InvitedEmail == user!.Email);
        if (!isMember) return Forbid();

        var subscriptions = await _db.Subscriptions
            .Include(s => s.User)
            .Where(s => s.GroupId == id)
            .ToListAsync();

        var response = new GroupResponse
        {
            Id = group.Id,
            Name = group.Name,
            OwnerDisplayName = group.Owner.DisplayName,
            OwnerId = group.OwnerId,
            CreatedAt = group.CreatedAt,
            Members = group.Members.Select(m => new GroupMemberResponse
            {
                Id = m.Id,
                Email = m.InvitedEmail,
                DisplayName = m.User?.DisplayName,
                Status = m.Status.ToString()
            }).ToList()
        };

        foreach (var sub in subscriptions)
        {
            var shares = await _db.SubscriptionMemberShares
                .Include(s => s.GroupMember).ThenInclude(m => m.User)
                .Where(s => s.SubscriptionId == sub.Id)
                .ToListAsync();

            response.Subscriptions.Add(new GroupSubscriptionResponse
            {
                Id = sub.Id,
                Name = sub.Name,
                Amount = sub.Amount,
                Currency = sub.Currency,
                NextBillingDate = sub.NextBillingDate,
                OwnerDisplayName = sub.User.DisplayName,
                OwnerId = sub.UserId,
                MemberShares = shares.Select(s => new MemberShareResponse
                {
                    GroupMemberId = s.GroupMemberId,
                    Email = s.GroupMember.InvitedEmail,
                    DisplayName = s.GroupMember.User?.DisplayName,
                    Percentage = s.Percentage,
                    Amount = sub.Amount * (s.Percentage / 100)
                }).ToList()
            });
        }

        return Ok(response);
    }

    [HttpPost("{id}/invite")]
    public async Task<IActionResult> InviteMember(Guid id, [FromBody] InviteToGroupRequest req)
    {
        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == id);
        if (group == null) return NotFound();
        if (group.OwnerId != CurrentUserId) return Forbid();

        var email = req.Email.ToLower().Trim();
        var owner = await _userManager.FindByIdAsync(CurrentUserId.ToString());

        if (string.Equals(owner!.Email, email, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new ErrorResponse(_loc["CannotInviteYourself"]));

        var exists = await _db.GroupMembers.AnyAsync(m => m.GroupId == id && m.InvitedEmail == email && m.Status != GroupMemberStatus.Declined);
        if (exists) return Conflict(new ErrorResponse(_loc["UserAlreadyInvited"]));

        var invitedUser = await _userManager.FindByEmailAsync(email);
        var member = new GroupMember
        {
            GroupId = id,
            InvitedEmail = email,
            UserId = invitedUser?.Id
        };
        _db.GroupMembers.Add(member);
        await _db.SaveChangesAsync();

        var lang = invitedUser?.PreferredLanguage ?? "cs";
        var link = $"{_config["ClientUrl"]}/groups/{id}";
        var (subject, body) = EmailTemplates.GroupInvite(lang, owner.DisplayName, group.Name, link);
        await _emailService.SendEmailAsync(email, subject, body);

        return Ok(new { message = _loc["InviteSentServer"] });
    }

    [HttpPost("{id}/respond")]
    public async Task<IActionResult> RespondToInvite(Guid id, [FromBody] RespondToGroupInviteRequest req)
    {
        var user = await _userManager.FindByIdAsync(CurrentUserId.ToString());
        var member = await _db.GroupMembers.FirstOrDefaultAsync(m =>
            m.GroupId == id && (m.UserId == CurrentUserId || m.InvitedEmail == user!.Email));

        if (member == null) return NotFound();
        if (member.Status != GroupMemberStatus.Pending) return BadRequest(new ErrorResponse(_loc["InviteAlreadyAnswered"]));

        member.UserId ??= CurrentUserId;
        member.Status = req.Accept ? GroupMemberStatus.Accepted : GroupMemberStatus.Declined;
        member.RespondedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok();
    }

    [HttpDelete("{id}/members/{memberId}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid memberId)
    {
        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == id);
        if (group == null) return NotFound();

        var member = await _db.GroupMembers.Include(m => m.User).FirstOrDefaultAsync(m => m.Id == memberId && m.GroupId == id);
        if (member == null) return NotFound();

        var isSelf = member.UserId == CurrentUserId;
        if (group.OwnerId != CurrentUserId && !isSelf) return Forbid();

        // Podíl odcházejícího člena spadne na vlastníka příslušného předplatného
        var shares = await _db.SubscriptionMemberShares
            .Include(s => s.Subscription)
            .Where(s => s.GroupMemberId == memberId)
            .ToListAsync();

        foreach (var share in shares)
        {
            var ownerShare = await _db.SubscriptionMemberShares
                .FirstOrDefaultAsync(s => s.SubscriptionId == share.SubscriptionId &&
                                           s.GroupMember.UserId == share.Subscription.UserId);
            // Vlastník předplatného nemusí mít vlastní GroupMember záznam – necháme řešit na klientovi/přepočtem níž
        }

        var affectedSubscriptionIds = shares.Select(s => s.SubscriptionId).Distinct().ToList();
        _db.SubscriptionMemberShares.RemoveRange(shares);
        _db.GroupMembers.Remove(member);
        await _db.SaveChangesAsync();

        // Notifikace zbylým členům skupiny
        var remainingMembers = await _db.GroupMembers
            .Where(m => m.GroupId == id && m.Status == GroupMemberStatus.Accepted)
            .ToListAsync();

        foreach (var m in remainingMembers)
        {
            var lang = m.User?.PreferredLanguage ?? "cs";
            var (subject, body) = EmailTemplates.GroupMemberLeft(lang, group.Name, member.InvitedEmail);
            await _emailService.SendEmailAsync(m.InvitedEmail, subject, body);
        }

        return Ok(new { affectedSubscriptionIds });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteGroup(Guid id)
    {
        var group = await _db.Groups
            .Include(g => g.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (group == null) return NotFound();
        if (group.OwnerId != CurrentUserId) return Forbid();

        // Odvázat předplatná od skupiny (nemažeme je)
        var subscriptions = await _db.Subscriptions
            .Where(s => s.GroupId == id)
            .ToListAsync();

        foreach (var sub in subscriptions)
        {
            sub.GroupId = null;
        }

        // Smazat sdílené podíly navázané na členy této skupiny
        var memberIds = group.Members.Select(m => m.Id).ToList();
        var shares = await _db.SubscriptionMemberShares
            .Where(s => memberIds.Contains(s.GroupMemberId))
            .ToListAsync();
        _db.SubscriptionMemberShares.RemoveRange(shares);

        // Notifikace přijatým členům (kromě vlastníka), než skupinu smažeme
        var acceptedMembers = group.Members
            .Where(m => m.Status == GroupMemberStatus.Accepted)
            .ToList();

        _db.GroupMembers.RemoveRange(group.Members);
        _db.Groups.Remove(group);
        await _db.SaveChangesAsync();

        foreach (var m in acceptedMembers)
        {
            var lang = m.User?.PreferredLanguage ?? "cs";
            var (subject, body) = EmailTemplates.GroupDeleted(lang, group.Name);
            await _emailService.SendEmailAsync(m.InvitedEmail, subject, body);
        }

        _logger.LogInformation("Skupina {GroupId} smazána uživatelem {UserId}", id, CurrentUserId);

        return Ok();
    }
}