using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialNetwork.SocialGraph.Entities;

namespace SocialNetwork.SocialGraph.Repositories.Database.Configurations;

public sealed class FriendRequestConfiguration : IEntityTypeConfiguration<FriendRequest>
{
    public void Configure(EntityTypeBuilder<FriendRequest> builder)
    {
        builder.ToTable("FriendRequests", table =>
        {
            table.HasCheckConstraint("CK_FriendRequests_DifferentUsers", "[SenderId] <> [ReceiverId]");
            table.HasCheckConstraint("CK_FriendRequests_NormalizedPair", "[PairFirstUserId] < [PairSecondUserId]");
            table.HasCheckConstraint(
                "CK_FriendRequests_SenderBelongsToPair",
                "([SenderId] = [PairFirstUserId] AND [ReceiverId] = [PairSecondUserId]) OR " +
                "([SenderId] = [PairSecondUserId] AND [ReceiverId] = [PairFirstUserId])");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new { x.PairFirstUserId, x.PairSecondUserId }).IsUnique();
        builder.HasIndex(x => new { x.ReceiverId, x.CreatedAt });
        builder.HasIndex(x => new { x.SenderId, x.CreatedAt });
    }
}
