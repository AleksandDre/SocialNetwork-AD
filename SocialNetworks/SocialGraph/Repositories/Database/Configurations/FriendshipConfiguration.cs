using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialNetwork.SocialGraph.Entities;

namespace SocialNetwork.SocialGraph.Repositories.Database.Configurations;

public sealed class FriendshipConfiguration : IEntityTypeConfiguration<Friendship>
{
    public void Configure(EntityTypeBuilder<Friendship> builder)
    {
        builder.ToTable("Friendships", table =>
        {
            table.HasCheckConstraint("CK_Friendships_NormalizedPair", "[UserId1] < [UserId2]");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new { x.UserId1, x.UserId2 }).IsUnique();
        builder.HasIndex(x => x.UserId1);
        builder.HasIndex(x => x.UserId2);
    }
}
