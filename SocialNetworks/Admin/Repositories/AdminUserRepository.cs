using Microsoft.EntityFrameworkCore;
using SocialNetwork.Api.Identity; 

namespace SocialNetwork.Admin.Repositories;

public sealed class AdminUserRepository(DbContext context) : IAdminUserRepository
{
    private DbSet<ApplicationUser> Users => context.Set<ApplicationUser>();

    public Task<ApplicationUser?> GetByIdAsync(Guid userId, CancellationToken ct = default) =>
        Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId, ct);

    public async Task<IReadOnlyList<ApplicationUser>> SearchAsync(
        string? search, bool? isActive, int skip, int take, CancellationToken ct = default)
    {
        ValidatePaging(skip, take);

        IQueryable<ApplicationUser> query = Users.AsNoTracking();

        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.Email!.Contains(term) ||
                x.FirstName.Contains(term) ||
                x.LastName.Contains(term));
        }

        return await query
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .ThenBy(x => x.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);
    }

    public Task<int> CountAsync(string? search, bool? isActive, CancellationToken ct = default)
    {
        IQueryable<ApplicationUser> query = Users;

        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.Email!.Contains(term) ||
                x.FirstName.Contains(term) ||
                x.LastName.Contains(term));
        }

        return query.CountAsync(ct);
    }

    public Task<int> CountAllAsync(CancellationToken ct = default) =>
        Users.CountAsync(ct);

    public Task<int> CountActiveAsync(CancellationToken ct = default) =>
        Users.CountAsync(x => x.IsActive, ct);

    private static void ValidatePaging(int skip, int take)
    {
        if (skip < 0) throw new ArgumentOutOfRangeException(nameof(skip));
        if (take is < 1 or > 200) throw new ArgumentOutOfRangeException(nameof(take));
    }
}
