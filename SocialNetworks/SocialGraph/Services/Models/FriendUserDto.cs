namespace SocialNetwork.SocialGraph.Services.Models;

public sealed record FriendUserDto(
    Guid Id,
    string FirstName,
    string LastName,
    string? Email);
