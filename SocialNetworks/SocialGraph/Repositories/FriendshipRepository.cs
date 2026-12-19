using Microsoft.EntityFrameworkCore;
using SocialNetwork.SocialGraph.Entities;
using SocialNetwork.SocialGraph.Entities.Interfaces;
using SocialNetwork.SocialGraph.Repositories.Database;

namespace SocialNetwork.SocialGraph.Repositories;

public sealed class FriendshipRepository(SocialGraphDbContext context)
    : BaseRepository<Friendship>(context), IFriendshipRepository
{
    public Task<bool> AreFriendsAsync(Guid a, Guid b, CancellationToken ct = default)
    {
        var (first, second) = Normalize(a, b);
        return DbSet.AnyAsync(x => x.UserId1 == first && x.UserId2 == second, ct);
    }

    public Task<Friendship?> GetByPairAsync(Guid a, Guid b, CancellationToken ct = default)
    {
        var (first, second) = Normalize(a, b);
        return DbSet.FirstOrDefaultAsync(
            x => x.UserId1 == first && x.UserId2 == second, ct);
    }

    public async Task<IReadOnlyList<Friendship>> GetFriendsAsync(
        Guid userId, int skip, int take, CancellationToken ct = default) =>
        await DbSet.AsNoTracking()
            .Where(x => x.UserId1 == userId || x.UserId2 == userId)
            .OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            .Skip(skip).Take(take).ToListAsync(ct);

    public Task<int> CountFriendsAsync(Guid userId, CancellationToken ct = default) =>
        DbSet.CountAsync(x => x.UserId1 == userId || x.UserId2 == userId, ct);

    private static (Guid First, Guid Second) Normalize(Guid a, Guid b) =>
        a.CompareTo(b) < 0 ? (a, b) : (b, a);
}
