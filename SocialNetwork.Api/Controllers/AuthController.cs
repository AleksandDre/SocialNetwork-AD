using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Api.Data;
using SocialNetwork.Api.Identity;

namespace SocialNetwork.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole<Guid>> roles,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext db,
    IConfiguration configuration) : ControllerBase
{
    public sealed record LoginRequest(string Email, string Password);
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
    public sealed record BootstrapRequest(string FirstName, string LastName, string Email, string Password);

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var email = request.Email?.Trim();
        var user = string.IsNullOrWhiteSpace(email) ? null : await users.FindByEmailAsync(email);
        if (user is null || !user.IsActive || !await users.CheckPasswordAsync(user, request.Password ?? string.Empty))
            return Unauthorized(new { message = "Invalid email or password." });

        return await IssueTokenAsync(user);
    }

    [AllowAnonymous]
    [HttpPost("admin-login")]
    public async Task<IActionResult> AdminLogin(LoginRequest request)
    {
        var email = request.Email?.Trim();
        var user = string.IsNullOrWhiteSpace(email) ? null : await users.FindByEmailAsync(email);
        if (user is null || !user.IsActive || !await users.CheckPasswordAsync(user, request.Password ?? string.Empty))
            return Unauthorized(new { message = "Invalid email or password." });
        if (!await users.IsInRoleAsync(user, "SuperAdmin"))
            return Forbid();
        return await IssueTokenAsync(user);
    }

    private async Task<IActionResult> IssueTokenAsync(ApplicationUser user)
    {
        var now = DateTime.UtcNow;
        var session = new ApiSession
        {
            Id = Guid.NewGuid(), UserId = user.Id, CreatedAtUtc = now, ExpiresAtUtc = now.AddMinutes(30)
        };
        db.ApiSessions.Add(session);
        await db.SaveChangesAsync();
        var principal = await signInManager.CreateUserPrincipalAsync(user);
        ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim("api_session_id", session.Id.ToString()));
        await HttpContext.SignInAsync(IdentityConstants.BearerScheme, principal,
            new AuthenticationProperties { IsPersistent = false, ExpiresUtc = session.ExpiresAtUtc });
        return new EmptyResult();
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        user.MustChangePassword = false;
        await users.UpdateAsync(user);
        await db.ApiSessions.Where(x => x.UserId == user.Id && x.RevokedAtUtc == null)
            .ExecuteUpdateAsync(x => x.SetProperty(s => s.RevokedAtUtc, DateTime.UtcNow));
        return Ok(new { message = "Password changed. Please log in again." });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var sessionValue = User.FindFirstValue("api_session_id");
        if (Guid.TryParse(sessionValue, out var sessionId))
            await db.ApiSessions.Where(x => x.Id == sessionId && x.RevokedAtUtc == null)
                .ExecuteUpdateAsync(x => x.SetProperty(s => s.RevokedAtUtc, DateTime.UtcNow));
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("initialize-superadmin")]
    public async Task<IActionResult> InitializeSuperAdmin(BootstrapRequest request, [FromHeader(Name = "X-Initialization-Key")] string? suppliedKey)
    {
        var expectedKey = configuration["Bootstrap:InitializationKey"];
        if (string.IsNullOrWhiteSpace(expectedKey) || suppliedKey != expectedKey) return Unauthorized();
        if (await users.GetUsersInRoleAsync("SuperAdmin") is { Count: > 0 })
            return Conflict(new { message = "SuperAdmin initialization has already been completed." });

        var role = await roles.FindByNameAsync("SuperAdmin");
        if (role is null)
        {
            var roleResult = await roles.CreateAsync(new IdentityRole<Guid>("SuperAdmin"));
            if (!roleResult.Succeeded) return BadRequest(new { errors = roleResult.Errors.Select(x => x.Description) });
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), UserName = request.Email.Trim(), Email = request.Email.Trim(),
            FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(), IsActive = true,
            MustChangePassword = false, EmailConfirmed = true, CreatedAt = DateTime.UtcNow
        };
        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded) return BadRequest(new { errors = created.Errors.Select(x => x.Description) });
        var added = await users.AddToRoleAsync(user, "SuperAdmin");
        if (!added.Succeeded) return BadRequest(new { errors = added.Errors.Select(x => x.Description) });
        return Created("/api/v1/auth/initialize-superadmin", new { user.Id, user.Email });
    }
}
