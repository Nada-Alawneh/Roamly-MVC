using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> entity)
    {
        entity.HasKey(e => e.BookingId).HasName("PK__Bookings__73951AED1FD97593");

        entity.ToTable("Bookings", "roamly", table =>
        {
            table.HasTrigger("TR_Bookings_Inbox");
            table.HasCheckConstraint("CK_Bookings_1", "PaymentMode IN ('Full','Split','None')");
            table.HasCheckConstraint("CK_Bookings_2", "PartySize > 0");
            table.HasCheckConstraint("CK_Bookings_3", "Status IN ('PendingPayment','Confirmed','Cancelled','Expired')");
            table.HasCheckConstraint("CK_Bookings_4", "ISJSON(TermsSnapshotJson) = 1");
            table.HasCheckConstraint("CK_Bookings_5", "GrossMinor > 0");
            table.HasCheckConstraint("CK_Bookings_6", "CommissionBasisPoints BETWEEN 0 AND 10000");
            table.HasCheckConstraint("CK_Bookings_7", "(ServiceId IS NOT NULL AND PackageId IS NULL AND CustomOfferId IS NULL) OR (ServiceId IS NULL AND PackageId IS NOT NULL)");
            table.HasCheckConstraint("CK_Bookings_8", "Status <> 'Confirmed' OR ConfirmedUtc IS NOT NULL");
            table.HasCheckConstraint("CK_Bookings_9", "(PayoutPaidUtc IS NULL AND PayoutReference IS NULL) OR (PayoutPaidUtc IS NOT NULL AND PayoutReference IS NOT NULL AND Status = 'Confirmed')");
            table.HasCheckConstraint("CK_Bookings_10", "PartnerId <> TravelerId");
        });

        entity.HasIndex(e => new { e.PackageId, e.ServiceDate, e.Status }, "IX_Bookings_Package");

        entity.HasIndex(e => new { e.PartnerId, e.Status, e.ServiceDate }, "IX_Bookings_Partner");

        entity.HasIndex(e => new { e.ServiceId, e.ServiceDate, e.Status }, "IX_Bookings_Service");

        entity.HasIndex(e => new { e.TravelerId, e.CreatedUtc }, "IX_Bookings_Traveler").IsDescending(false, true);

        entity.HasIndex(e => e.PayoutReference, "UX_Bookings_PayoutReference")
            .IsUnique()
            .HasFilter("([PayoutReference] IS NOT NULL)");

        entity.Property(e => e.BookingId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.CommissionBasisPoints).HasDefaultValue((short)2000);
        entity.Property(e => e.CommissionMinor).HasComputedColumnSql("(CONVERT([bigint],round((CONVERT([decimal](24,0),[GrossMinor])*[CommissionBasisPoints])/(10000.0),(0))))", true);
        entity.Property(e => e.ConfirmedUtc).HasPrecision(3);
        entity.Property(e => e.CreatedUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");
        entity.Property(e => e.CurrencyCode)
            .HasMaxLength(3)
            .IsUnicode(false)
            .IsFixedLength();
        entity.Property(e => e.OfferTitle).HasMaxLength(160);
        entity.Property(e => e.PartnerDueMinor).HasComputedColumnSql("([GrossMinor]-CONVERT([bigint],round((CONVERT([decimal](24,0),[GrossMinor])*[CommissionBasisPoints])/(10000.0),(0))))", true);
        entity.Property(e => e.PaymentExpiresUtc).HasPrecision(3);
        entity.Property(e => e.PaymentMode)
            .HasMaxLength(5)
            .IsUnicode(false);
        entity.Property(e => e.PayoutPaidUtc).HasPrecision(3);
        entity.Property(e => e.PayoutReference).HasMaxLength(160);
        entity.Property(e => e.Status)
            .HasMaxLength(16)
            .IsUnicode(false)
            .HasDefaultValue("PendingPayment");

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.Bookings)
            .HasForeignKey(d => d.CurrencyCode)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Bookings__Curren__1C873BEC");

        entity.HasOne(d => d.Traveler).WithMany(p => p.Bookings)
            .HasForeignKey(d => d.TravelerId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Bookings__Travel__17C286CF");

        entity.HasOne(d => d.AgencyPackage).WithMany(p => p.Bookings)
            .HasPrincipalKey(p => new { p.PackageId, p.AgencyId })
            .HasForeignKey(d => new { d.PackageId, d.PartnerId })
            .HasConstraintName("FK__Bookings__22401542");

        entity.HasOne(d => d.SupplierService).WithMany(p => p.Bookings)
            .HasPrincipalKey(p => new { p.ServiceId, p.SupplierId })
            .HasForeignKey(d => new { d.ServiceId, d.PartnerId })
            .HasConstraintName("FK__Bookings__214BF109");

        entity.HasOne(d => d.CustomPackageOffer).WithMany(p => p.Bookings)
            .HasPrincipalKey(p => new { p.CustomOfferId, p.PackageId, p.TravelerId })
            .HasForeignKey(d => new { d.CustomOfferId, d.PackageId, d.TravelerId })
            .HasConstraintName("FK__Bookings__4589517F");
    }
}
