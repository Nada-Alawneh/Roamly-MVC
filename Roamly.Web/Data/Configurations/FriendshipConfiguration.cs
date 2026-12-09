using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class FriendshipConfiguration : IEntityTypeConfiguration<Friendship>
{
    public void Configure(EntityTypeBuilder<Friendship> entity)
    {
        entity.HasKey(e => new { e.RequesterId, e.AddresseeId }).HasName("PK__Friendsh__EE7D247824ACE87D");

        entity.ToTable("Friendships", "roamly", table =>
        {
            table.HasCheckConstraint("CK_Friendships_1", "Status IN ('Pending','Accepted','Declined')");
            table.HasCheckConstraint("CK_Friendships_2", "RequesterId <> AddresseeId");
        });

        entity.HasIndex(e => new { e.PairLow, e.PairHigh }, "UQ__Friendsh__D73AA88DBFE6FDFF").IsUnique().HasFilter(null);

        entity.Property(e => e.PairHigh).HasComputedColumnSql("(case when [RequesterId]<[AddresseeId] then [AddresseeId] else [RequesterId] end)", true);
        entity.Property(e => e.PairLow).HasComputedColumnSql("(case when [RequesterId]<[AddresseeId] then [RequesterId] else [AddresseeId] end)", true);
        entity.Property(e => e.Status)
            .HasMaxLength(10)
            .IsUnicode(false);

        entity.HasOne(d => d.Addressee).WithMany(p => p.FriendshipAddressees)
            .HasForeignKey(d => d.AddresseeId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Friendshi__Addre__6CD828CA");

        entity.HasOne(d => d.Requester).WithMany(p => p.FriendshipRequesters)
            .HasForeignKey(d => d.RequesterId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Friendshi__Reque__6BE40491");
    }
}

