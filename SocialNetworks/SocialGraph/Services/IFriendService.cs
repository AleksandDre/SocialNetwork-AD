using SocialNetwork.SocialGraph.Services.Models;

namespace SocialNetwork.SocialGraph.Services;

public interface IFriendService
{
    Task SendRequestAsync(Guid senderId, Guid receiverId, CancellationToken ct = default);
    Task AcceptRequestAsync(Guid currentUserId, Guid requestId, CancellationToken ct = default);
    Task RejectRequestAsync(Guid currentUserId, Guid requestId, CancellationToken ct = default);
    Task CancelRequestAsync(Guid currentUserId, Guid requestId, CancellationToken ct = default);
    Task RemoveFriendAsync(Guid currentUserId, Guid otherUserId, CancellationToken ct = default);
    Task<IReadOnlyList<FriendUserDto>> GetFriendsAsync(Guid userId, int skip, int take, CancellationToken ct = default);
    Task<IReadOnlyList<FriendUserDto>> GetMutualFriendsAsync(Guid firstUserId, Guid secondUserId, CancellationToken ct = default);
}
