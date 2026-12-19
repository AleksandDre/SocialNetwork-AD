namespace SocialNetwork.Admin.Entities;

public sealed class AdminAuditLog
{
    public Guid Id { get; set; }

    public Guid AdminId { get; set; }

    public string Action { get; set; } = null!;

    public string EntityType { get; set; } = null!;
    public Guid EntityId { get; set; }

    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; }
}
