namespace SocialNetwork.Api.Identity;

public sealed class ApiSession
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public ApplicationUser? User { get; set; }
}
