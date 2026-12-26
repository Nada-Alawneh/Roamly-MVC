using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class SupplierServiceConfiguration : IEntityTypeConfiguration<SupplierService>
{
    public void Configure(EntityTypeBuilder<SupplierService> entity)
    {
        entity.Property(row => row.CreatedUtc).HasPrecision(3).HasDefaultValueSql("(sysutcdatetime())");
        entity.HasKey(e => e.ServiceId).HasName("PK__Supplier__C51BB00AD40B500E");

        entity.ToTable("SupplierServices", "roamly", table =>
        {
            table.HasCheckConstraint("CK_SupplierServices_1", "PricingUnit IN ('Person','Vehicle','Group')");
            table.HasCheckConstraint("CK_SupplierServices_2", "Capacity > 0");
            table.HasCheckConstraint("CK_SupplierServices_3", "PriceMinor > 0");
            table.HasCheckConstraint("CK_SupplierServices_4", "Status IN ('Draft','Published','Unpublished','Archived')");
        });

        entity.HasIndex(e => new { e.ServiceId, e.BranchId, e.SupplierId }, "UQ__Supplier__3A46D491EEDDD5C1").IsUnique();

        entity.HasIndex(e => new { e.ServiceId, e.SupplierId }, "UQ__Supplier__91A5D660218A184B").IsUnique();

        entity.Property(e => e.ServiceId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.CurrencyCode)
            .HasMaxLength(3)
            .IsUnicode(false)
            .IsFixedLength();
        entity.Property(e => e.Description).HasMaxLength(2000);
        entity.Property(e => e.HeritageDish).HasMaxLength(120);
        entity.Property(e => e.AvailabilityNotes).HasMaxLength(500);
        entity.Property(e => e.HostName).HasMaxLength(120);
        entity.Property(e => e.PricingUnit)
            .HasMaxLength(10)
            .IsUnicode(false)
            .HasDefaultValue("Person");
        entity.Property(e => e.Status)
            .HasMaxLength(12)
            .IsUnicode(false)
            .HasDefaultValue("Draft");
        entity.Property(e => e.Title).HasMaxLength(160);
        entity.Property(e => e.UpdatedUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(d => d.Branch).WithMany(p => p.SupplierServices)
            .HasForeignKey(d => d.BranchId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__SupplierS__Branc__0B91BA14");

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.SupplierServices)
            .HasForeignKey(d => d.CurrencyCode)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__SupplierS__Curre__10566F31");

        entity.HasOne(d => d.Place).WithMany(p => p.SupplierServices)
            .HasForeignKey(d => d.PlaceId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__SupplierS__Place__0C85DE4D");

        entity.HasOne(d => d.Supplier).WithMany(p => p.SupplierServices)
            .HasForeignKey(d => d.SupplierId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__SupplierS__Suppl__0A9D95DB");
    }
}
