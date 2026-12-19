using Microsoft.EntityFrameworkCore;
using SocialNetwork.SocialGraph.Entities;
using SocialNetwork.SocialGraph.Entities.Interfaces;
using SocialNetwork.SocialGraph.Repositories.Database;

namespace SocialNetwork.SocialGraph.Repositories;

public sealed class FriendRequestRepository(SocialGraphDbContext context)
    : BaseRepository<FriendRequest>(context), IFriendRequestRepository
{
    public Task<FriendRequest?> GetByPairAsync(Guid first, Guid second, CancellationToken ct = default)
    {
        var (low, high) = Normalize(first, second);
        return DbSet.FirstOrDefaultAsync(
            x => x.PairFirstUserId == low && x.PairSecondUserId == high, ct);
    }

    public async Task<IReadOnlyList<FriendRequest>> GetIncomingAsync(
        Guid id, int skip, int take, CancellationToken ct = default) =>
        await DbSet.AsNoTracking()
            .Where(x => x.ReceiverId == id)
            .OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            .Skip(skip).Take(take).ToListAsync(ct);

    public async Task<IReadOnlyList<FriendRequest>> GetOutgoingAsync(
        Guid id, int skip, int take, CancellationToken ct = default) =>
        await DbSet.AsNoTracking()
            .Where(x => x.SenderId == id)
            .OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            .Skip(skip).Take(take).ToListAsync(ct);

    public Task<int> CountIncomingAsync(Guid id, CancellationToken ct = default) =>
        DbSet.CountAsync(x => x.ReceiverId == id, ct);

    public Task<int> CountOutgoingAsync(Guid id, CancellationToken ct = default) =>
        DbSet.CountAsync(x => x.SenderId == id, ct);

    private static (Guid First, Guid Second) Normalize(Guid a, Guid b) =>
        a.CompareTo(b) < 0 ? (a, b) : (b, a);
}
