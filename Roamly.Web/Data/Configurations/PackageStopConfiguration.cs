using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class PackageStopConfiguration : IEntityTypeConfiguration<PackageStop>
{
    public void Configure(EntityTypeBuilder<PackageStop> entity)
    {
        entity.HasKey(e => new { e.PackageId, e.StopNumber }).HasName("PK__PackageS__9BAB3B458CDA7D07");

        entity.ToTable("PackageStops", "roamly", table =>
        {
            table.HasCheckConstraint("CK_PackageStops_1", "StopNumber > 0");
        });

        entity.HasOne(d => d.Package).WithMany(p => p.PackageStops)
            .HasForeignKey(d => d.PackageId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__PackageSt__Packa__3493CFA7");

        entity.HasOne(d => d.Place).WithMany(p => p.PackageStops)
            .HasForeignKey(d => d.PlaceId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__PackageSt__Place__367C1819");
    }
}
