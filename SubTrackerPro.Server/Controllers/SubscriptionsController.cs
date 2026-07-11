using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using SubTrackerPro.Server.Data;
using SubTrackerPro.Server.DTOs;
using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Entities.Configuration;
using SubTrackerPro.Server.Resources;
using SubTrackerPro.Server.Services;
using System.Security.Claims;

namespace SubTrackerPro.Server.Controllers;

[ApiController]
[Route("api/subscriptions")]
[Authorize]
public class SubscriptionsController : ControllerBase
{
    private readonly AppDbContext _db;
    IStringLocalizer<SharedResources> _loc;
    IQrPaymentService _qrService;

    public SubscriptionsController(AppDbContext db, IStringLocalizer<SharedResources> loc, IQrPaymentService qrService)
    {
        _db = db;
        _loc = loc;
        _qrService = qrService;
    }

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await _db.Subscriptions
            .Where(s => s.UserId == CurrentUserId)
            .OrderBy(s => s.NextBillingDate)
            .Select(s => ToDto(s))
            .ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var sub = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == CurrentUserId);
        return sub is null ? NotFound() : Ok(ToDto(sub));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SubscriptionDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var entity = new SubscriptionEntity
        {
            Id              = dto.Id == Guid.Empty ? Guid.NewGuid() : dto.Id,
            UserId          = CurrentUserId,
            Name            = dto.Name.Trim(),
            Description     = dto.Description?.Trim(),
            Amount          = dto.Amount,
            Currency        = dto.Currency,
            BillingCycle    = dto.BillingCycle,
            NextBillingDate = dto.NextBillingDate.ToUniversalTime(),
            Category        = dto.Category,
            Color           = dto.Color,
            IsActive        = dto.IsActive,
            CreatedAt       = DateTime.UtcNow
        };

        _db.Subscriptions.Add(entity);
        await _db.SaveChangesAsync();
        return Created($"api/subscriptions/{entity.Id}", ToDto(entity));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SubscriptionDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var entity = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == CurrentUserId);
        if (entity is null) return NotFound();

        entity.Name            = dto.Name.Trim();
        entity.Description     = dto.Description?.Trim();
        entity.Amount          = dto.Amount;
        entity.Currency        = dto.Currency;
        entity.BillingCycle    = dto.BillingCycle;
        entity.NextBillingDate = dto.NextBillingDate.ToUniversalTime();
        entity.Category        = dto.Category;
        entity.Color           = dto.Color;
        entity.IsActive        = dto.IsActive;

        await _db.SaveChangesAsync();
        return Ok(ToDto(entity));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var entity = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == CurrentUserId);
        if (entity is null) return NotFound();

        var relatedShares = await _db.SubscriptionShares
            .Where(sh => sh.SubscriptionId == id)
            .ToListAsync();
        _db.SubscriptionShares.RemoveRange(relatedShares);

        var relatedMemberShares = await _db.SubscriptionMemberShares
            .Where(s => s.SubscriptionId == id)
            .ToListAsync();
        _db.SubscriptionMemberShares.RemoveRange(relatedMemberShares);

        _db.Subscriptions.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:guid}/assign-group")]
    public async Task<IActionResult> AssignToGroup(Guid id, [FromBody] AssignSubscriptionToGroupRequest req)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == id && s.UserId == CurrentUserId);
        if (sub == null) return NotFound();

        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == req.GroupId);
        if (group == null) return NotFound(new ErrorResponse(_loc["GroupNotFound"]));

        var isMember = group.OwnerId == CurrentUserId ||
                       await _db.GroupMembers.AnyAsync(m => m.GroupId == req.GroupId && m.UserId == CurrentUserId && m.Status == GroupMemberStatus.Accepted);
        if (!isMember) return Forbid();

        sub.GroupId = req.GroupId;
        await _db.SaveChangesAsync();

        // Defaultně rozděl rovným dílem mezi vlastníka a přijaté členy
        var acceptedMembers = await _db.GroupMembers
            .Where(m => m.GroupId == req.GroupId && m.Status == GroupMemberStatus.Accepted)
            .ToListAsync();

        var existingShares = _db.SubscriptionMemberShares.Where(s => s.SubscriptionId == id);
        _db.SubscriptionMemberShares.RemoveRange(existingShares);

        if (acceptedMembers.Any())
        {
            var equalShare = Math.Round(100m / (acceptedMembers.Count + 1), 2); // +1 = vlastník
            foreach (var member in acceptedMembers)
            {
                _db.SubscriptionMemberShares.Add(new SubscriptionMemberShare
                {
                    SubscriptionId = id,
                    GroupMemberId = member.Id,
                    Percentage = equalShare
                });
            }
            await _db.SaveChangesAsync();
        }

        return Ok(new { message = _loc["SubscriptionAssignedToGroup"] });
    }

    [HttpDelete("{id:guid}/assign-group")]
    public async Task<IActionResult> RemoveFromGroup(Guid id)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == id && s.UserId == CurrentUserId);
        if (sub == null) return NotFound();

        var shares = await _db.SubscriptionMemberShares.Where(s => s.SubscriptionId == id).ToListAsync();
        _db.SubscriptionMemberShares.RemoveRange(shares);

        sub.GroupId = null;
        await _db.SaveChangesAsync();

        return Ok();
    }

    [HttpPut("{id:guid}/member-shares")]
    public async Task<IActionResult> UpdateMemberShares(Guid id, [FromBody] UpdateMemberSharesRequest req)
    {
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.Id == id && s.UserId == CurrentUserId);
        if (sub == null) return NotFound();
        if (sub.GroupId == null) return BadRequest(new ErrorResponse(_loc["SubscriptionNotInGroup"]));

        var totalPercentage = req.Shares.Sum(s => s.Percentage);
        if (totalPercentage > 100)
            return BadRequest(new ErrorResponse(_loc["SharesExceed100"]));

        var validMemberIds = await _db.GroupMembers
            .Where(m => m.GroupId == sub.GroupId && m.Status == GroupMemberStatus.Accepted)
            .Select(m => m.Id)
            .ToListAsync();

        foreach (var entry in req.Shares)
        {
            if (!validMemberIds.Contains(entry.GroupMemberId))
                return BadRequest(new ErrorResponse(_loc["InvalidGroupMember"]));
            if (entry.Percentage < 0)
                return BadRequest(new ErrorResponse(_loc["PercentageCannotBeNegative"]));
        }

        var existingShares = await _db.SubscriptionMemberShares.Where(s => s.SubscriptionId == id).ToListAsync();
        _db.SubscriptionMemberShares.RemoveRange(existingShares);

        foreach (var entry in req.Shares.Where(e => e.Percentage > 0))
        {
            _db.SubscriptionMemberShares.Add(new SubscriptionMemberShare
            {
                SubscriptionId = id,
                GroupMemberId = entry.GroupMemberId,
                Percentage = entry.Percentage
            });
        }

        await _db.SaveChangesAsync();
        return Ok(new { message = _loc["SharesUpdated"] });
    }

    [HttpGet("{id:guid}/group-qr")]
    public async Task<IActionResult> GetGroupPaymentQr(Guid id)
    {
        var sub = await _db.Subscriptions.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (sub == null || sub.GroupId == null) return NotFound();

        var myMember = await _db.GroupMembers
            .FirstOrDefaultAsync(m => m.GroupId == sub.GroupId && m.UserId == CurrentUserId && m.Status == GroupMemberStatus.Accepted);
        if (myMember == null) return Forbid();

        var myShare = await _db.SubscriptionMemberShares
            .FirstOrDefaultAsync(s => s.SubscriptionId == id && s.GroupMemberId == myMember.Id);
        if (myShare == null) return NotFound(new ErrorResponse(_loc["NoShareAssigned"]));

        if (string.IsNullOrWhiteSpace(sub.User.Iban))
            return BadRequest(new ErrorResponse(_loc["OwnerNoBankAccountServer"]));

        var amount = sub.Amount * (myShare.Percentage / 100);
        var qrBytes = _qrService.GeneratePaymentQrCode(sub.User.Iban, amount, sub.Currency, sub.Name);
        return File(qrBytes, "image/png");
    }

    [HttpGet("group-shared")]
    public async Task<IActionResult> GetGroupSharedSubscriptions()
    {
        var myMemberships = await _db.GroupMembers
            .Where(m => m.UserId == CurrentUserId && m.Status == GroupMemberStatus.Accepted)
            .Select(m => new { m.Id, m.GroupId })
            .ToListAsync();

        var memberIds = myMemberships.Select(m => m.Id).ToList();

        var shares = await _db.SubscriptionMemberShares
            .Include(s => s.Subscription).ThenInclude(sub => sub.Group)
            .Where(s => memberIds.Contains(s.GroupMemberId))
            .ToListAsync();

        var result = shares.Select(s => new
        {
            subscriptionId = s.SubscriptionId,
            subscriptionName = s.Subscription.Name,
            amount = s.Subscription.Amount * (s.Percentage / 100),
            currency = s.Subscription.Currency,
            nextBillingDate = s.Subscription.NextBillingDate,
            color = s.Subscription.Color,
            groupId = s.Subscription.GroupId,
            groupName = s.Subscription.Group != null ? s.Subscription.Group.Name : "",
            percentage = s.Percentage
        });

        return Ok(result);
    }

    private static SubscriptionDto ToDto(SubscriptionEntity s) => new()
    {
        Id              = s.Id,
        Name            = s.Name,
        Description     = s.Description,
        Amount          = s.Amount,
        Currency        = s.Currency,
        BillingCycle    = s.BillingCycle,
        NextBillingDate = s.NextBillingDate,
        Category        = s.Category,
        Color           = s.Color,
        IsActive        = s.IsActive,
        CreatedAt       = s.CreatedAt
    };
}
