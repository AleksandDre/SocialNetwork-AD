using SocialNetwork.Api.Identity; 

namespace SocialNetwork.Admin.Repositories;

public interface IAdminUserRepository
{
    Task<ApplicationUser?> GetByIdAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<ApplicationUser>> SearchAsync(
        string? search, bool? isActive, int skip, int take, CancellationToken ct = default);
    Task<int> CountAsync(string? search, bool? isActive, CancellationToken ct = default);
    Task<int> CountAllAsync(CancellationToken ct = default);
    Task<int> CountActiveAsync(CancellationToken ct = default);
}
