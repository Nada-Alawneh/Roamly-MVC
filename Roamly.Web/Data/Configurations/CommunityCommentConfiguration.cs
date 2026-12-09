using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class CommunityCommentConfiguration : IEntityTypeConfiguration<CommunityComment>
{
    public void Configure(EntityTypeBuilder<CommunityComment> entity)
    {
        entity.HasKey(e => e.CommentId).HasName("PK__Communit__C3B4DFCAAA2E70EA");

        entity.ToTable("CommunityComments", "roamly");

        entity.Property(e => e.Body).HasMaxLength(1500);
        entity.Property(e => e.CreatedUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(d => d.Author).WithMany(p => p.CommunityComments)
            .HasForeignKey(d => d.AuthorId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Community__Autho__3BFFE745");

        entity.HasOne(d => d.Post).WithMany(p => p.CommunityComments)
            .HasForeignKey(d => d.PostId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Community__PostI__3B0BC30C");
    }
}
