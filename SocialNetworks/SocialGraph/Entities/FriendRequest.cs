namespace SocialNetwork.SocialGraph.Entities;

public sealed class FriendRequest : AuditColumns
{
    public Guid Id { get; set; }

    public Guid SenderId { get; set; }
    public Guid ReceiverId { get; set; }

    public Guid PairFirstUserId { get; set; }
    public Guid PairSecondUserId { get; set; }
}
