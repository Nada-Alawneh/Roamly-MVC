using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class PaymentShareConfiguration : IEntityTypeConfiguration<PaymentShare>
{
    public void Configure(EntityTypeBuilder<PaymentShare> entity)
    {
        entity.HasKey(e => e.ShareId).HasName("PK__PaymentS__D32A3FEE8F0F50BA");

        entity.ToTable("PaymentShares", "roamly", table =>
        {
            table.HasCheckConstraint("CK_PaymentShares_1", "AmountMinor > 0");
            table.HasCheckConstraint("CK_PaymentShares_2", "(PaidUtc IS NULL AND ProviderCode IS NULL AND ProviderReference IS NULL) OR (PaidUtc IS NOT NULL AND ProviderCode IS NOT NULL AND ProviderReference IS NOT NULL)");
        });

        entity.HasIndex(e => new { e.BookingId, e.PayerId }, "UQ__PaymentS__1338A46AB95DEFD3").IsUnique();

        entity.HasIndex(e => new { e.ProviderCode, e.ProviderReference }, "UX_Shares_ProviderReference")
            .IsUnique()
            .HasFilter("([ProviderReference] IS NOT NULL)");

        entity.Property(e => e.ShareId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.PaidUtc).HasPrecision(3);
        entity.Property(e => e.ProviderCode)
            .HasMaxLength(32)
            .IsUnicode(false);
        entity.Property(e => e.ProviderReference).HasMaxLength(160);

        entity.HasOne(d => d.Booking).WithMany(p => p.PaymentShares)
            .HasForeignKey(d => d.BookingId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__PaymentSh__Booki__2AD55B43");

        entity.HasOne(d => d.Payer).WithMany(p => p.PaymentShares)
            .HasForeignKey(d => d.PayerId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__PaymentSh__Payer__2BC97F7C");
    }
}
