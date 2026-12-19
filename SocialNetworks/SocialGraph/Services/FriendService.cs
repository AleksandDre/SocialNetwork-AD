using SocialNetwork.Admin.Repositories;
using SocialNetwork.SocialGraph.Entities;
using SocialNetwork.SocialGraph.Entities.Exceptions;
using SocialNetwork.SocialGraph.Entities.Interfaces;
using SocialNetwork.SocialGraph.Services.Models;

namespace SocialNetwork.SocialGraph.Services;

public sealed class FriendService(
    IUnitOfWork unitOfWork,
    IAdminUserRepository users) : IFriendService
{
    private const int PageSize = 200;

    public async Task SendRequestAsync(
        Guid senderId, Guid receiverId, CancellationToken ct = default)
    {
        if (senderId == Guid.Empty || receiverId == Guid.Empty)
            throw new ArgumentException("User IDs cannot be empty.");

        if (senderId == receiverId)
            throw new InvalidOperationException("You cannot send a friend request to yourself.");

        if (await users.GetByIdAsync(senderId, ct) is null ||
            await users.GetByIdAsync(receiverId, ct) is null)
            throw new KeyNotFoundException("Sender or receiver was not found.");

        if (await unitOfWork.Friendships.AreFriendsAsync(senderId, receiverId, ct))
            throw new InvalidOperationException("These users are already friends.");

        if (await unitOfWork.FriendRequests.GetByPairAsync(senderId, receiverId, ct) is not null)
            throw new InvalidOperationException("A friend request already exists for this pair.");

        var (first, second) = Normalize(senderId, receiverId);

        var request = new FriendRequest
        {
            Id = Guid.NewGuid(),
            SenderId = senderId,
            ReceiverId = receiverId,
            PairFirstUserId = first,
            PairSecondUserId = second
        };

        await unitOfWork.FriendRequests.AddAsync(request, ct);

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DuplicateKeyException)
        {
            throw new InvalidOperationException("A friend request already exists for this pair.");
        }
    }

    public async Task AcceptRequestAsync(
        Guid currentUserId, Guid requestId, CancellationToken ct = default)
    {
        var request = await GetRequestOrThrow(requestId, ct);

        if (request.ReceiverId != currentUserId)
            throw new UnauthorizedAccessException("Only the receiver can accept this request.");

        await unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var friendship = new Friendship
            {
                Id = Guid.NewGuid(),
                UserId1 = request.PairFirstUserId,
                UserId2 = request.PairSecondUserId
            };

            await unitOfWork.Friendships.AddAsync(friendship, ct);
            unitOfWork.FriendRequests.Remove(request);

            await unitOfWork.CommitTransactionAsync(ct);
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task RejectRequestAsync(
        Guid currentUserId, Guid requestId, CancellationToken ct = default)
    {
        var request = await GetRequestOrThrow(requestId, ct);

        if (request.ReceiverId != currentUserId)
            throw new UnauthorizedAccessException("Only the receiver can reject this request.");

        unitOfWork.FriendRequests.Remove(request);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task CancelRequestAsync(
        Guid currentUserId, Guid requestId, CancellationToken ct = default)
    {
        var request = await GetRequestOrThrow(requestId, ct);

        if (request.SenderId != currentUserId)
            throw new UnauthorizedAccessException("Only the sender can cancel this request.");

        unitOfWork.FriendRequests.Remove(request);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task RemoveFriendAsync(
        Guid currentUserId, Guid otherUserId, CancellationToken ct = default)
    {
        var friendship = await unitOfWork.Friendships.GetByPairAsync(currentUserId, otherUserId, ct)
            ?? throw new KeyNotFoundException("Friendship was not found.");

        unitOfWork.Friendships.Remove(friendship);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<FriendUserDto>> GetFriendsAsync(
        Guid userId, int skip, int take, CancellationToken ct = default)
    {
        ValidatePaging(skip, take);

        var friendships = await unitOfWork.Friendships.GetFriendsAsync(userId, skip, take, ct);
        var friendIds = friendships.Select(x => OtherUserId(x, userId)).ToList();

        return await LoadUsersAsync(friendIds, ct);
    }

    public async Task<IReadOnlyList<FriendUserDto>> GetMutualFriendsAsync(
        Guid firstUserId, Guid secondUserId, CancellationToken ct = default)
    {
        if (firstUserId == Guid.Empty || secondUserId == Guid.Empty)
            throw new ArgumentException("User IDs cannot be empty.");
        if (firstUserId == secondUserId)
            throw new InvalidOperationException("Choose two different users.");

        var firstFriendIds = await GetAllFriendIdsAsync(firstUserId, ct);
        var secondFriendIds = await GetAllFriendIdsAsync(secondUserId, ct);

        var mutualIds = firstFriendIds.Intersect(secondFriendIds).ToList();
        return await LoadUsersAsync(mutualIds, ct);
    }

    private async Task<FriendRequest> GetRequestOrThrow(Guid requestId, CancellationToken ct) =>
        await unitOfWork.FriendRequests.GetByIdAsync(requestId, ct)
        ?? throw new KeyNotFoundException("Friend request was not found.");

    private async Task<HashSet<Guid>> GetAllFriendIdsAsync(Guid userId, CancellationToken ct)
    {
        var result = new HashSet<Guid>();
        var skip = 0;

        while (true)
        {
            var page = await unitOfWork.Friendships.GetFriendsAsync(userId, skip, PageSize, ct);
            foreach (var friendship in page)
                result.Add(OtherUserId(friendship, userId));

            if (page.Count < PageSize)
                break;

            skip += PageSize;
        }

        return result;
    }

    private async Task<IReadOnlyList<FriendUserDto>> LoadUsersAsync(
        IEnumerable<Guid> ids, CancellationToken ct)
    {
        var result = new List<FriendUserDto>();

        foreach (var id in ids.Distinct())
        {
            var user = await users.GetByIdAsync(id, ct);
            if (user is not null)
            {
                result.Add(new FriendUserDto(
                    user.Id,
                    user.FirstName,
                    user.LastName,
                    user.Email));
            }
        }

        return result;
    }

    private static Guid OtherUserId(Friendship friendship, Guid currentUserId)
    {
        if (friendship.UserId1 == currentUserId) return friendship.UserId2;
        if (friendship.UserId2 == currentUserId) return friendship.UserId1;

        throw new InvalidOperationException("The friendship row does not contain the requested user.");
    }

    private static (Guid First, Guid Second) Normalize(Guid a, Guid b) =>
        a.CompareTo(b) < 0 ? (a, b) : (b, a);

    private static void ValidatePaging(int skip, int take)
    {
        if (skip < 0) throw new ArgumentOutOfRangeException(nameof(skip));
        if (take is < 1 or > 200) throw new ArgumentOutOfRangeException(nameof(take));
    }
}
