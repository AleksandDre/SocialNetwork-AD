using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Admin.Services;
using SocialNetwork.Api.Data;
using SocialNetwork.Api.Identity;

namespace SocialNetwork.Api.Controllers;

[ApiController]
[Authorize(Roles = "SuperAdmin")]
[Route("api/v1/admin")]
public sealed class AdminController(
    IAdminService admin,
    UserManager<ApplicationUser> users,
    ApplicationDbContext db) : ControllerBase
{
    public sealed record CreateUserRequest(string FirstName, string LastName, string Email);
    public sealed record StatusReasonRequest(string Reason);
    public sealed record UpdateUserRequest(string FirstName, string LastName, string Email);

    [HttpGet("users")]
    public async Task<IActionResult> SearchUsers([FromQuery] string? search, [FromQuery] bool? isActive,
        [FromQuery] int skip = 0, [FromQuery] int take = 50, CancellationToken ct = default)
    {
        var items = await admin.SearchUsersAsync(search, isActive, skip, take, ct);
        var counts = await admin.GetUserCountsAsync(ct);
        return Ok(new { items, counts });
    }

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser(CreateUserRequest request)
    {
        var email = request.Email.Trim();
        if (await users.FindByEmailAsync(email) is not null) return Conflict(new { message = "Email is already registered." });
        var temporaryPassword = $"Tmp!{Guid.NewGuid():N}aA1";
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), UserName = email, Email = email,
            FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(),
            IsActive = true, MustChangePassword = true, CreatedAt = DateTime.UtcNow, EmailConfirmed = true
        };
        var result = await users.CreateAsync(user, temporaryPassword);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        var roleResult = await users.AddToRoleAsync(user, "User");
        if (!roleResult.Succeeded)
        {
            await users.DeleteAsync(user);
            return BadRequest(new { errors = roleResult.Errors.Select(x => x.Description) });
        }
        await AddAuditAsync("UserCreated", user.Id, "User account created by SuperAdmin.");
        return Created($"/api/v1/admin/users/{user.Id}", new { user.Id, user.Email, temporaryPassword });
    }

    [HttpPut("users/{userId:guid}")]
    public async Task<IActionResult> UpdateUser(Guid userId, UpdateUserRequest request)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return NotFound();
        var email = request.Email.Trim();
        var existing = await users.FindByEmailAsync(email);
        if (existing is not null && existing.Id != userId) return Conflict(new { message = "Email is already registered." });
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            user.Email = email;
            user.UserName = email;
            user.NormalizedEmail = users.NormalizeEmail(email);
            user.NormalizedUserName = users.NormalizeName(email);
        }
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        await AddAuditAsync("UserUpdated", userId, "User profile updated by SuperAdmin.");
        return NoContent();
    }

    [HttpPost("users/{userId:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid userId, StatusReasonRequest request)
    {
        var actorId = GetActorId();
        try { await admin.DeactivateUserAsync(actorId, userId, request.Reason, HttpContext.RequestAborted); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        await RevokeAllSessions(userId);
        return NoContent();
    }

    [HttpPost("users/{userId:guid}/reactivate")]
    public async Task<IActionResult> Reactivate(Guid userId, StatusReasonRequest request)
    {
        try { await admin.ReactivateUserAsync(GetActorId(), userId, request.Reason, HttpContext.RequestAborted); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        return NoContent();
    }

    [HttpGet("audit")]
    public async Task<IActionResult> Audit([FromQuery] Guid? adminId, [FromQuery] string? entityType,
        [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc,
        [FromQuery] int skip = 0, [FromQuery] int take = 50, CancellationToken ct = default)
    {
        var logs = await admin.GetAuditPageAsync(adminId, entityType, fromUtc, toUtc, skip, take, ct);
        var count = await admin.CountAuditLogsAsync(adminId, entityType, fromUtc, toUtc, ct);
        return Ok(new { items = logs, count });
    }

    private Guid GetActorId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private async Task RevokeAllSessions(Guid userId) =>
        await db.ApiSessions.Where(x => x.UserId == userId && x.RevokedAtUtc == null)
            .ExecuteUpdateAsync(x => x.SetProperty(s => s.RevokedAtUtc, DateTime.UtcNow));

    private async Task AddAuditAsync(string action, Guid targetId, string reason)
    {
        db.AdminAuditLogs.Add(new SocialNetwork.Admin.Entities.AdminAuditLog
        {
            Id = Guid.NewGuid(), AdminId = GetActorId(), Action = action, EntityType = "User",
            EntityId = targetId, Reason = reason, CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }
}
