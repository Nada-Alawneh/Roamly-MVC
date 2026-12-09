using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class CommunityPostConfiguration : IEntityTypeConfiguration<CommunityPost>
{
    public void Configure(EntityTypeBuilder<CommunityPost> entity)
    {
        entity.HasKey(e => e.PostId).HasName("PK__Communit__AA126018576AC4D1");

        entity.ToTable("CommunityPosts", "roamly", table =>
        {
            table.HasCheckConstraint("CK_CommunityPosts_1", "Kind IN ('Story','Tip','Review')");
            table.HasCheckConstraint("CK_CommunityPosts_2", "Rating BETWEEN 1 AND 5");
            table.HasCheckConstraint("CK_CommunityPosts_3", "(Kind = 'Review' AND Rating IS NOT NULL AND BookingId IS NOT NULL) OR (Kind <> 'Review' AND Rating IS NULL)");
        });

        entity.HasIndex(e => e.CreatedUtc, "IX_CommunityPosts_Created").IsDescending();

        entity.HasIndex(e => e.BookingId, "UX_CommunityPosts_BookingReview")
            .IsUnique()
            .HasFilter("([Kind]='Review')");

        entity.Property(e => e.PostId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.Body).HasMaxLength(3000);
        entity.Property(e => e.CreatedUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");
        entity.Property(e => e.Kind)
            .HasMaxLength(8)
            .IsUnicode(false);

        entity.HasOne(d => d.Author).WithMany(p => p.CommunityPosts)
            .HasForeignKey(d => d.AuthorId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Community__Autho__318258D2");

        entity.HasOne(d => d.Booking).WithOne(p => p.CommunityPost)
            .HasForeignKey<CommunityPost>(d => d.BookingId)
            .HasConstraintName("FK__Community__Booki__345EC57D");

        entity.HasOne(d => d.Partner).WithMany(p => p.CommunityPosts)
            .HasForeignKey(d => d.PartnerId)
            .HasConstraintName("FK__Community__Partn__336AA144");

        entity.HasOne(d => d.Place).WithMany(p => p.CommunityPosts)
            .HasForeignKey(d => d.PlaceId)
            .HasConstraintName("FK__Community__Place__32767D0B");

        entity.HasMany(d => d.Accounts).WithMany(p => p.Posts)
            .UsingEntity<Dictionary<string, object>>(
                "CommunityLike",
                r => r.HasOne<Account>().WithMany()
                    .HasForeignKey("AccountId")
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Community__Accou__40C49C62"),
                l => l.HasOne<CommunityPost>().WithMany()
                    .HasForeignKey("PostId")
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__Community__PostI__3FD07829"),
                j =>
                {
                    j.HasKey("PostId", "AccountId").HasName("PK__Communit__D95BBA42D6C605CB");
                    j.ToTable("CommunityLikes", "roamly");
                });
    }
}
