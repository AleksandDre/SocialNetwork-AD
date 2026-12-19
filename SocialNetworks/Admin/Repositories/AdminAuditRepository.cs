using Microsoft.EntityFrameworkCore;
using SocialNetwork.Admin.Entities;

namespace SocialNetwork.Admin.Repositories;

public sealed class AdminAuditRepository(DbContext context) : IAdminAuditRepository
{
    private DbSet<AdminAuditLog> Logs => context.Set<AdminAuditLog>();

    public async Task AddAsync(AdminAuditLog entry, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        await Logs.AddAsync(entry, ct);
    }

    public Task<AdminAuditLog?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Logs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<AdminAuditLog>> GetPageAsync(
        Guid? adminId, string? entityType, DateTime? fromUtc, DateTime? toUtc,
        int skip, int take, CancellationToken ct = default)
    {
        ValidatePaging(skip, take);

        var query = ApplyFilters(adminId, entityType, fromUtc, toUtc);

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip(skip)
            .Take(take)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public Task<int> CountAsync(
        Guid? adminId, string? entityType, DateTime? fromUtc, DateTime? toUtc,
        CancellationToken ct = default) =>
        ApplyFilters(adminId, entityType, fromUtc, toUtc).CountAsync(ct);

    private IQueryable<AdminAuditLog> ApplyFilters(
        Guid? adminId, string? entityType, DateTime? fromUtc, DateTime? toUtc)
    {
        IQueryable<AdminAuditLog> query = Logs;

        if (adminId.HasValue)
            query = query.Where(x => x.AdminId == adminId.Value);

        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(x => x.EntityType == entityType);

        if (fromUtc.HasValue)
            query = query.Where(x => x.CreatedAt >= fromUtc.Value);

        if (toUtc.HasValue)
            query = query.Where(x => x.CreatedAt < toUtc.Value);

        return query;
    }

    private static void ValidatePaging(int skip, int take)
    {
        if (skip < 0) throw new ArgumentOutOfRangeException(nameof(skip));
        if (take is < 1 or > 200) throw new ArgumentOutOfRangeException(nameof(take));
    }
}
