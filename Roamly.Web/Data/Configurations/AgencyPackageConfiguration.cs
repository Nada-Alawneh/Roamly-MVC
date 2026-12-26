using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class AgencyPackageConfiguration : IEntityTypeConfiguration<AgencyPackage>
{
    public void Configure(EntityTypeBuilder<AgencyPackage> entity)
    {
        entity.Property(row => row.CreatedUtc).HasPrecision(3).HasDefaultValueSql("(sysutcdatetime())");
        entity.HasKey(e => e.PackageId).HasName("PK__AgencyPa__322035CC1BA7776E");

        entity.ToTable("AgencyPackages", "roamly", table =>
        {
            table.HasCheckConstraint("CK_AgencyPackages_1", "Capacity > 0");
            table.HasCheckConstraint("CK_AgencyPackages_2", "Audience IN ('Local','Inbound','Both')");
            table.HasCheckConstraint("CK_AgencyPackages_3", "PriceMinor > 0");
            table.HasCheckConstraint("CK_AgencyPackages_4", "HotelCostMinor >= 0");
            table.HasCheckConstraint("CK_AgencyPackages_5", "TransportCostMinor >= 0");
            table.HasCheckConstraint("CK_AgencyPackages_6", "OtherCostMinor >= 0");
            table.HasCheckConstraint("CK_AgencyPackages_7", "Status IN ('Draft','Published','Unpublished','Archived')");
            table.HasCheckConstraint("CK_AgencyPackages_8", "EndDate IS NULL OR StartDate IS NULL OR EndDate >= StartDate");
            table.HasCheckConstraint("CK_AgencyPackages_9", "Status <> 'Published' OR (StartDate IS NOT NULL AND EndDate IS NOT NULL AND Capacity IS NOT NULL AND Audience IS NOT NULL AND MeetingPoint IS NOT NULL AND EndPoint IS NOT NULL)");
        });

        entity.HasIndex(e => new { e.PackageId, e.AgencyId }, "UQ__AgencyPa__9B7C61A05A9E68BE").IsUnique();

        entity.Property(e => e.PackageId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.Accommodation).HasMaxLength(500);
        entity.Property(e => e.Audience)
            .HasMaxLength(12)
            .IsUnicode(false);
        entity.Property(e => e.CancellationTerms).HasMaxLength(1200);
        entity.Property(e => e.CurrencyCode)
            .HasMaxLength(3)
            .IsUnicode(false)
            .IsFixedLength();
        entity.Property(e => e.Description).HasMaxLength(2000);
        entity.Property(e => e.EndPoint).HasMaxLength(200);
        entity.Property(e => e.Excludes).HasMaxLength(1200);
        entity.Property(e => e.Includes).HasMaxLength(1200);
        entity.Property(e => e.MeetingPoint).HasMaxLength(200);
        entity.Property(e => e.Status)
            .HasMaxLength(12)
            .IsUnicode(false)
            .HasDefaultValue("Draft");
        entity.Property(e => e.Title).HasMaxLength(160);
        entity.Property(e => e.Transport).HasMaxLength(500);
        entity.Property(e => e.UpdatedUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(d => d.Agency).WithMany(p => p.AgencyPackages)
            .HasForeignKey(d => d.AgencyId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__AgencyPac__Agenc__1DB06A4F");

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.AgencyPackages)
            .HasForeignKey(d => d.CurrencyCode)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__AgencyPac__Curre__2180FB33");

        entity.HasOne(d => d.Place).WithMany(p => p.AgencyPackages)
            .HasForeignKey(d => d.PlaceId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__AgencyPac__Place__1EA48E88");

        entity.HasMany(d => d.Categories).WithMany(p => p.Packages)
            .UsingEntity<Dictionary<string, object>>(
                "PackageCategory",
                r => r.HasOne<Category>().WithMany()
                    .HasForeignKey("CategoryId")
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__PackageCa__Categ__2DE6D218"),
                l => l.HasOne<AgencyPackage>().WithMany()
                    .HasForeignKey("PackageId")
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__PackageCa__Packa__2CF2ADDF"),
                j =>
                {
                    j.HasKey("PackageId", "CategoryId").HasName("PK__PackageC__93B0A66CC654087D");
                    j.ToTable("PackageCategories", "roamly");
                });
    }
}
