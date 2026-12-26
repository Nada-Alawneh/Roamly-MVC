using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class CoordinationRequestConfiguration : IEntityTypeConfiguration<CoordinationRequest>
{
    public void Configure(EntityTypeBuilder<CoordinationRequest> entity)
    {
        entity.Property(row => row.CreatedUtc).HasPrecision(3).HasDefaultValueSql("(sysutcdatetime())");
        entity.HasKey(e => e.RequestId).HasName("PK__Coordina__33A8517A3DCC4AC3");

        entity.ToTable("CoordinationRequests", "roamly", table =>
        {
            table.HasTrigger("TR_CoordinationRequests_Inbox");
            table.HasCheckConstraint("CK_CoordinationRequests_1", "GroupSize > 0");
            table.HasCheckConstraint("CK_CoordinationRequests_2", "BudgetMinor >= 0");
            table.HasCheckConstraint("CK_CoordinationRequests_3", "Status IN ('Pending','NeedsDetails','Quoted','Declined','Confirmed','Cancelled')");
            table.HasCheckConstraint("CK_CoordinationRequests_4", "QuotedMinor > 0");
            table.HasCheckConstraint("CK_CoordinationRequests_5", "(SettledUtc IS NULL AND SettlementReference IS NULL) OR (SettledUtc IS NOT NULL AND SettlementReference IS NOT NULL AND Status = 'Confirmed')");
            table.HasCheckConstraint("CK_CoordinationRequests_6", "AgencyId <> SupplierId");
            table.HasCheckConstraint("CK_CoordinationRequests_7", "Status NOT IN ('Quoted','Confirmed') OR (QuotedMinor IS NOT NULL AND QuoteExpiresUtc IS NOT NULL)");
            table.HasCheckConstraint("CK_CoordinationRequests_8", "Status <> 'Declined' OR Reason IS NOT NULL");
            table.HasCheckConstraint("CK_CoordinationRequests_9", "AttachedDayNumber IS NULL OR Status = 'Confirmed'");
        });

        entity.HasIndex(e => new { e.SupplierId, e.Status }, "IX_Coordination_Supplier");

        entity.Property(e => e.RequestId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.PerPerson).HasDefaultValue(false);
        entity.Property(e => e.Activity).HasMaxLength(160);
        entity.Property(e => e.ActivityLocalTime).HasPrecision(0);
        entity.Property(e => e.CurrencyCode)
            .HasMaxLength(3)
            .IsUnicode(false)
            .IsFixedLength();
        entity.Property(e => e.QuoteExpiresUtc).HasPrecision(3);
        entity.Property(e => e.Reason).HasMaxLength(500);
        entity.Property(e => e.RequestDetails).HasMaxLength(1500);
        entity.Property(e => e.SettledUtc).HasPrecision(3);
        entity.Property(e => e.SettlementReference).HasMaxLength(160);
        entity.Property(e => e.Status)
            .HasMaxLength(16)
            .IsUnicode(false)
            .HasDefaultValue("Pending");

        entity.HasOne(d => d.Agency).WithMany(p => p.CoordinationRequestAgencies)
            .HasForeignKey(d => d.AgencyId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Coordinat__Agenc__40F9A68C");

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.CoordinationRequests)
            .HasForeignKey(d => d.CurrencyCode)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Coordinat__Curre__45BE5BA9");

        entity.HasOne(d => d.Place).WithMany(p => p.CoordinationRequests)
            .HasForeignKey(d => d.PlaceId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Coordinat__Place__42E1EEFE");

        entity.HasOne(d => d.Supplier).WithMany(p => p.CoordinationRequestSuppliers)
            .HasForeignKey(d => d.SupplierId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Coordinat__Suppl__41EDCAC5");

        entity.HasOne(d => d.AgencyPackage).WithMany(p => p.CoordinationRequests)
            .HasPrincipalKey(p => new { p.PackageId, p.AgencyId })
            .HasForeignKey(d => new { d.PackageId, d.AgencyId })
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__CoordinationRequ__498EEC8D");

        entity.HasOne(d => d.PackageDay).WithMany(p => p.CoordinationRequests)
            .HasForeignKey(d => new { d.PackageId, d.AttachedDayNumber })
            .HasConstraintName("FK__CoordinationRequ__4A8310C6");

        entity.HasOne(d => d.SupplierService).WithMany(p => p.CoordinationRequests)
            .HasPrincipalKey(p => new { p.ServiceId, p.SupplierId })
            .HasForeignKey(d => new { d.ServiceId, d.SupplierId })
            .HasConstraintName("FK__CoordinationRequ__4B7734FF");
    }
}
