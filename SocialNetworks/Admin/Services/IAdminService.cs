using SocialNetwork.Admin.Entities;
using SocialNetwork.Admin.Services.Models;

namespace SocialNetwork.Admin.Services;

public interface IAdminService
{
    Task<IReadOnlyList<AdminUserDto>> SearchUsersAsync(
        string? search, bool? isActive, int skip, int take, CancellationToken ct = default);
    Task<AdminUserCountsDto> GetUserCountsAsync(CancellationToken ct = default);
    Task DeactivateUserAsync(Guid adminId, Guid targetUserId, string reason, CancellationToken ct = default);
    Task ReactivateUserAsync(Guid adminId, Guid targetUserId, string reason, CancellationToken ct = default);
    Task<IReadOnlyList<AdminAuditLog>> GetAuditPageAsync(
        Guid? adminId, string? entityType, DateTime? fromUtc, DateTime? toUtc,
        int skip, int take, CancellationToken ct = default);
    Task<int> CountAuditLogsAsync(
        Guid? adminId, string? entityType, DateTime? fromUtc, DateTime? toUtc,
        CancellationToken ct = default);
}
