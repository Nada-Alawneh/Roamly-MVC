using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class SupplierInquiryConfiguration : IEntityTypeConfiguration<SupplierInquiry>
{
    public void Configure(EntityTypeBuilder<SupplierInquiry> entity)
    {
        entity.ToTable("SupplierInquiries", "roamly", table =>
        {
            table.HasCheckConstraint("CK_SupplierInquiries_1", "GroupSize > 0");
            table.HasCheckConstraint("CK_SupplierInquiries_2", "Status IN ('Pending','Quoted','Declined','Cancelled','Added')");
        });
        entity.HasKey(row => row.Id);
        entity.Property(row => row.Id).HasDefaultValueSql("(newsequentialid())");
        entity.Property(row => row.Activity).HasMaxLength(160);
        entity.Property(row => row.ActivityArabic).HasMaxLength(160);
        entity.Property(row => row.Details).HasMaxLength(1500);
        entity.Property(row => row.Answer).HasMaxLength(500);
        entity.Property(row => row.Status).HasMaxLength(12).IsUnicode(false);
        entity.Property(row => row.LocalTime).HasPrecision(0);
        entity.Property(row => row.QuoteExpiresUtc).HasPrecision(3);
        entity.Property(row => row.CreatedUtc).HasPrecision(3).HasDefaultValueSql("(sysutcdatetime())");
        entity.HasIndex(row => new { row.SupplierId, row.Status });
        entity.HasIndex(row => row.AgencyId);
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.AgencyId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.SupplierId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<SupplierService>().WithMany().HasForeignKey(row => row.ServiceId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Place>().WithMany().HasForeignKey(row => row.PlaceId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<CoordinationRequest>().WithMany().HasForeignKey(row => row.RequestId).OnDelete(DeleteBehavior.NoAction);
    }
}
