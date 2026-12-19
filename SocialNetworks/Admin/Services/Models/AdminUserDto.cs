namespace SocialNetwork.Admin.Services.Models;

public sealed record AdminUserDto(
    Guid Id,
    string FirstName,
    string LastName,
    string? Email,
    bool IsActive);

public sealed record AdminUserCountsDto(
    int TotalUsers,
    int ActiveUsers,
    int InactiveUsers);
