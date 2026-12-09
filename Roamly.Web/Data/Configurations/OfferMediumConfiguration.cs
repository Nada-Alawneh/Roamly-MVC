using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class OfferMediumConfiguration : IEntityTypeConfiguration<OfferMedium>
{
    public void Configure(EntityTypeBuilder<OfferMedium> entity)
    {
        entity.HasKey(e => e.MediaId).HasName("PK__OfferMed__B2C2B5CF92ED3A13");

        entity.ToTable("OfferMedia", "roamly", table =>
        {
            table.HasCheckConstraint("CK_OfferMedia_1", "MediaKind IN ('Image','Video')");
            table.HasCheckConstraint("CK_OfferMedia_2", "SortOrder >= 0");
            table.HasCheckConstraint("CK_OfferMedia_3", "(ServiceId IS NULL AND PackageId IS NOT NULL) OR (ServiceId IS NOT NULL AND PackageId IS NULL)");
        });

        entity.HasIndex(e => new { e.PackageId, e.SortOrder }, "UX_OfferMedia_Package")
            .IsUnique()
            .HasFilter("([PackageId] IS NOT NULL)");

        entity.HasIndex(e => new { e.ServiceId, e.SortOrder }, "UX_OfferMedia_Service")
            .IsUnique()
            .HasFilter("([ServiceId] IS NOT NULL)");

        entity.Property(e => e.MediaKind)
            .HasMaxLength(5)
            .IsUnicode(false);
        entity.Property(e => e.StorageKey).HasMaxLength(450);

        entity.HasOne(d => d.Package).WithMany(p => p.OfferMedia)
            .HasForeignKey(d => d.PackageId)
            .HasConstraintName("FK__OfferMedi__Packa__3A4CA8FD");

        entity.HasOne(d => d.Service).WithMany(p => p.OfferMedia)
            .HasForeignKey(d => d.ServiceId)
            .HasConstraintName("FK__OfferMedi__Servi__395884C4");
    }
}
