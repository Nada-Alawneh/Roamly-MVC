using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class PlanPurchaseConfiguration : IEntityTypeConfiguration<PlanPurchase>
{
    public void Configure(EntityTypeBuilder<PlanPurchase> entity)
    {
        entity.HasKey(e => e.PurchaseId).HasName("PK__PlanPurc__6B0A6BBE586E8984");

        entity.ToTable("PlanPurchases", "roamly", table =>
        {
            table.HasCheckConstraint("CK_PlanPurchases_1", "CreditsRemaining >= 0");
            table.HasCheckConstraint("CK_PlanPurchases_2", "ChargeKind IN ('Registration','Subscription','TripCredit')");
            table.HasCheckConstraint("CK_PlanPurchases_3", "AmountMinor >= 0");
            table.HasCheckConstraint("CK_PlanPurchases_4", "Status IN ('Pending','Paid','Failed','Refunded')");
            table.HasCheckConstraint("CK_PlanPurchases_5", "Status <> 'Paid' OR (PaidUtc IS NOT NULL AND ( (ChargeKind = 'Registration' AND StartsUtc IS NULL AND EndsUtc IS NULL AND CreditsRemaining IS NULL) OR (ChargeKind = 'Subscription' AND StartsUtc IS NOT NULL AND EndsUtc IS NOT NULL AND EndsUtc > StartsUtc AND CreditsRemaining IS NULL) OR (ChargeKind = 'TripCredit' AND StartsUtc IS NOT NULL AND EndsUtc IS NULL AND CreditsRemaining IS NOT NULL) ))");
        });

        entity.HasIndex(e => new { e.AccountId, e.Status, e.ChargeKind }, "IX_PlanPurchases_Account");

        entity.HasIndex(e => e.AccountId, "UX_PlanPurchases_PaidRegistration")
            .IsUnique()
            .HasFilter("([ChargeKind]='Registration' AND [Status]='Paid')");

        entity.HasIndex(e => e.PaymentReference, "UX_PlanPurchases_PaymentRef")
            .IsUnique()
            .HasFilter("([PaymentReference] IS NOT NULL)");

        entity.Property(e => e.PurchaseId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.ChargeKind)
            .HasMaxLength(16)
            .IsUnicode(false);
        entity.Property(e => e.CreatedUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");
        entity.Property(e => e.CurrencyCode)
            .HasMaxLength(3)
            .IsUnicode(false)
            .IsFixedLength();
        entity.Property(e => e.EndsUtc).HasPrecision(3);
        entity.Property(e => e.PaidUtc).HasPrecision(3);
        entity.Property(e => e.PaymentReference).HasMaxLength(160);
        entity.Property(e => e.PlanCode)
            .HasMaxLength(32)
            .IsUnicode(false);
        entity.Property(e => e.StartsUtc).HasPrecision(3);
        entity.Property(e => e.Status)
            .HasMaxLength(12)
            .IsUnicode(false);

        entity.HasOne(d => d.Account).WithOne(p => p.PlanPurchase)
            .HasForeignKey<PlanPurchase>(d => d.AccountId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__PlanPurch__Accou__6A30C649");

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.PlanPurchases)
            .HasForeignKey(d => d.CurrencyCode)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__PlanPurch__Curre__6D0D32F4");

        entity.HasOne(d => d.PlanCodeNavigation).WithMany(p => p.PlanPurchases)
            .HasForeignKey(d => d.PlanCode)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__PlanPurch__PlanC__6B24EA82");
    }
}
