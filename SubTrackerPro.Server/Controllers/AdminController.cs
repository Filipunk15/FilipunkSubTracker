using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubTrackerPro.Server.Data;
using SubTrackerPro.Server.DTOs;
using SubTrackerPro.Server.Entities;

namespace SubTrackerPro.Server.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;

    public AdminController(UserManager<ApplicationUser> userManager, AppDbContext db)
    {
        _userManager = userManager;
        _db = db;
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
                SubscriptionCount = subCount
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

        return Ok();
    }

    [HttpDelete("users/{id}")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var currentUserId = User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (currentUserId == id.ToString())
            return BadRequest(new ErrorResponse("Nemůžete smazat vlastní účet."));

        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound();

        await _userManager.DeleteAsync(user);
        return Ok();
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        var users = await _userManager.Users.ToListAsync();

        var stats = new AdminStatsResponse
        {
            TotalUsers = users.Count,
            FreeUsers = users.Count(u => u.Plan == "Free"),
            ProUsers = users.Count(u => u.Plan == "Pro"),
            ConfirmedEmails = users.Count(u => u.EmailConfirmed),
            TotalSubscriptions = await _db.Subscriptions.CountAsync(),
            ActiveSubscriptions = await _db.Subscriptions.CountAsync(s => s.IsActive)
        };

        return Ok(stats);
    }
}