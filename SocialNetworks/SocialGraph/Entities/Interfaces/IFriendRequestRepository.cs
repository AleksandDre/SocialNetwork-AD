namespace SocialNetwork.SocialGraph.Entities.Interfaces;

public interface IFriendRequestRepository : IBaseRepository<FriendRequest>
{
    Task<FriendRequest?> GetByPairAsync(Guid firstUserId, Guid secondUserId, CancellationToken ct = default);
    Task<IReadOnlyList<FriendRequest>> GetIncomingAsync(Guid userId, int skip, int take, CancellationToken ct = default);
    Task<IReadOnlyList<FriendRequest>> GetOutgoingAsync(Guid userId, int skip, int take, CancellationToken ct = default);
    Task<int> CountIncomingAsync(Guid userId, CancellationToken ct = default);
    Task<int> CountOutgoingAsync(Guid userId, CancellationToken ct = default);
}
