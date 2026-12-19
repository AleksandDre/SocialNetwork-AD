namespace SocialNetwork.SocialGraph.Entities.Interfaces;

public interface IUnitOfWork
{
    IFriendRequestRepository FriendRequests { get; }
    IFriendshipRepository Friendships { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitTransactionAsync(CancellationToken ct = default);
    Task RollbackTransactionAsync(CancellationToken ct = default);
}
