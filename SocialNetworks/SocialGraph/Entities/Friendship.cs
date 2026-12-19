namespace SocialNetwork.SocialGraph.Entities;

public sealed class Friendship : AuditColumns
{
    public Guid Id { get; set; }
    public Guid UserId1 { get; set; }
    public Guid UserId2 { get; set; }
}
