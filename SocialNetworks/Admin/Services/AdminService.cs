using Microsoft.EntityFrameworkCore;
using SocialNetwork.Admin.Entities;
using SocialNetwork.Admin.Repositories;
using SocialNetwork.Admin.Services.Models;
using SocialNetwork.Api.Identity;

namespace SocialNetwork.Admin.Services;

public sealed class AdminService(
    IAdminUserRepository users,
    IAdminAuditRepository audit,
    DbContext applicationDbContext) : IAdminService
{
    public async Task<IReadOnlyList<AdminUserDto>> SearchUsersAsync(
        string? search, bool? isActive, int skip, int take, CancellationToken ct = default)
    {
        var found = await users.SearchAsync(search, isActive, skip, take, ct);

        return found.Select(x => new AdminUserDto(
            x.Id, x.FirstName, x.LastName, x.Email, x.IsActive)).ToList();
    }

    public async Task<AdminUserCountsDto> GetUserCountsAsync(CancellationToken ct = default)
    {
        var total = await users.CountAllAsync(ct);
        var active = await users.CountActiveAsync(ct);
        return new AdminUserCountsDto(total, active, total - active);
    }

    public Task DeactivateUserAsync(
        Guid adminId, Guid targetUserId, string reason, CancellationToken ct = default) =>
        SetUserActiveAsync(adminId, targetUserId, false, reason, ct);

    public Task ReactivateUserAsync(
        Guid adminId, Guid targetUserId, string reason, CancellationToken ct = default) =>
        SetUserActiveAsync(adminId, targetUserId, true, reason, ct);

    public async Task<IReadOnlyList<AdminAuditLog>> GetAuditPageAsync(
        Guid? adminId, string? entityType, DateTime? fromUtc, DateTime? toUtc,
        int skip, int take, CancellationToken ct = default) =>
        await audit.GetPageAsync(adminId, entityType, fromUtc, toUtc, skip, take, ct);

    public Task<int> CountAuditLogsAsync(
        Guid? adminId, string? entityType, DateTime? fromUtc, DateTime? toUtc,
        CancellationToken ct = default) =>
        audit.CountAsync(adminId, entityType, fromUtc, toUtc, ct);

    private async Task SetUserActiveAsync(
        Guid adminId, Guid targetUserId, bool isActive, string reason, CancellationToken ct)
    {
        if (adminId == Guid.Empty)
            throw new ArgumentException("The authenticated admin ID is required.", nameof(adminId));
        if (targetUserId == Guid.Empty)
            throw new ArgumentException("The target user ID is required.", nameof(targetUserId));
        if (adminId == targetUserId)
            throw new InvalidOperationException("An admin cannot change their own active status through this operation.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("A reason is required for this admin action.", nameof(reason));

        var target = await users.GetByIdAsync(targetUserId, ct)
            ?? throw new KeyNotFoundException("Target user was not found.");

        if (target.IsActive == isActive)
            throw new InvalidOperationException(isActive
                ? "The user is already active."
                : "The user is already deactivated.");

        applicationDbContext.Attach(target);
        target.IsActive = isActive;
        applicationDbContext.Entry(target).Property(x => x.IsActive).IsModified = true;

        await audit.AddAsync(new AdminAuditLog
        {
            Id = Guid.NewGuid(),
            AdminId = adminId,
            Action = isActive ? "UserReactivated" : "UserDeactivated",
            EntityType = "User",
            EntityId = targetUserId,
            Reason = reason.Trim(),
            CreatedAt = DateTime.UtcNow
        }, ct);

        await applicationDbContext.SaveChangesAsync(ct);
    }
}
