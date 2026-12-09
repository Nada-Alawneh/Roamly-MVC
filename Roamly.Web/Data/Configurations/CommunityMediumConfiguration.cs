using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class CommunityMediumConfiguration : IEntityTypeConfiguration<CommunityMedium>
{
    public void Configure(EntityTypeBuilder<CommunityMedium> entity)
    {
        entity.HasKey(e => e.MediaId).HasName("PK__Communit__B2C2B5CFF50AE4AD");

        entity.ToTable("CommunityMedia", "roamly", table =>
        {
            table.HasCheckConstraint("CK_CommunityMedia_1", "MediaKind IN ('Image','Video')");
        });

        entity.Property(e => e.MediaKind)
            .HasMaxLength(5)
            .IsUnicode(false);
        entity.Property(e => e.StorageKey).HasMaxLength(450);

        entity.HasOne(d => d.Post).WithMany(p => p.CommunityMedia)
            .HasForeignKey(d => d.PostId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Community__PostI__43A1090D");
    }
}
