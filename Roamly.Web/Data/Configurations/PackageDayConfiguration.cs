using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class PackageDayConfiguration : IEntityTypeConfiguration<PackageDay>
{
    public void Configure(EntityTypeBuilder<PackageDay> entity)
    {
        entity.Property(day => day.TransportDetails).HasMaxLength(500);
        entity.Property(day => day.Meals).HasMaxLength(250);
        entity.Property(day => day.HotelName).HasMaxLength(180);
        entity.Property(day => day.HotelReference).HasMaxLength(160);
        entity.HasOne<Place>().WithMany().HasForeignKey(day => day.DestinationId).OnDelete(DeleteBehavior.NoAction);
        entity.HasKey(e => new { e.PackageId, e.DayNumber }).HasName("PK__PackageD__C30FE2A9C7F18724");

        entity.ToTable("PackageDays", "roamly", table =>
        {
            table.HasCheckConstraint("CK_PackageDays_1", "DayNumber > 0");
        });

        entity.Property(e => e.Details).HasMaxLength(2000);
        entity.Property(e => e.Title).HasMaxLength(160);

        entity.HasOne(d => d.Package).WithMany(p => p.PackageDays)
            .HasForeignKey(d => d.PackageId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__PackageDa__Packa__30C33EC3");
    }
}
