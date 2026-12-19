namespace SocialNetwork.SocialGraph.Entities.Interfaces;

public interface IFriendshipRepository : IBaseRepository<Friendship>
{
    Task<bool> AreFriendsAsync(Guid firstUserId, Guid secondUserId, CancellationToken ct = default);
    Task<Friendship?> GetByPairAsync(Guid firstUserId, Guid secondUserId, CancellationToken ct = default);
    Task<IReadOnlyList<Friendship>> GetFriendsAsync(Guid userId, int skip, int take, CancellationToken ct = default);
    Task<int> CountFriendsAsync(Guid userId, CancellationToken ct = default);
}
