using SocialNetwork.Admin.Entities;

namespace SocialNetwork.Admin.Repositories;

public interface IAdminAuditRepository
{
    Task AddAsync(AdminAuditLog entry, CancellationToken ct = default);
    Task<AdminAuditLog?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<AdminAuditLog>> GetPageAsync(
        Guid? adminId, string? entityType, DateTime? fromUtc, DateTime? toUtc,
        int skip, int take, CancellationToken ct = default);
    Task<int> CountAsync(
        Guid? adminId, string? entityType, DateTime? fromUtc, DateTime? toUtc,
        CancellationToken ct = default);
}
