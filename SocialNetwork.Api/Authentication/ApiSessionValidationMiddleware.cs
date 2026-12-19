using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Api.Data;

namespace SocialNetwork.Api.Authentication;

public sealed class ApiSessionValidationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ApplicationDbContext db)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var sessionClaim = context.User.FindFirstValue("api_session_id");
            var userClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(sessionClaim, out var sessionId) || !Guid.TryParse(userClaim, out var userId))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            var session = await db.ApiSessions.AsNoTracking()
                .Where(x => x.Id == sessionId && x.UserId == userId)
                .Select(x => new { x.ExpiresAtUtc, x.RevokedAtUtc, x.User!.IsActive, x.User.MustChangePassword })
                .SingleOrDefaultAsync(context.RequestAborted);

            if (session is null || session.RevokedAtUtc.HasValue || session.ExpiresAtUtc <= DateTime.UtcNow || !session.IsActive)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            if (session.MustChangePassword && !IsAllowedDuringPasswordChange(context.Request))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { message = "Password change is required before using this resource." });
                return;
            }
        }

        await next(context);
    }

    private static bool IsAllowedDuringPasswordChange(HttpRequest request) =>
        request.Path.StartsWithSegments("/api/v1/auth/change-password") ||
        request.Path.StartsWithSegments("/api/v1/auth/logout") ||
        request.Path.StartsWithSegments("/api/v1/users/me");
}
