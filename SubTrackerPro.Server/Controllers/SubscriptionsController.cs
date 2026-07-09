using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubTrackerPro.Server.Data;
using SubTrackerPro.Server.DTOs;
using SubTrackerPro.Server.Entities.Configuration;

namespace SubTrackerPro.Server.Controllers;

[ApiController]
[Route("api/subscriptions")]
[Authorize]
public class SubscriptionsController : ControllerBase
{
    private readonly AppDbContext _db;
    public SubscriptionsController(AppDbContext db) => _db = db;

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

        _db.Subscriptions.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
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
