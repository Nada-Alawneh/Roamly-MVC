using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public void Configure(EntityTypeBuilder<Plan> entity)
    {
        entity.Property(e => e.IsRegistration).HasDefaultValue(false);

        entity.HasKey(e => e.PlanCode).HasName("PK__Plans__DDC8069AE134A8CF");

        entity.ToTable("Plans", "roamly", table =>
        {
            table.HasCheckConstraint("CK_Plans_1", "AudienceRole IN ('Traveler','Supplier','Agency')");
            table.HasCheckConstraint("CK_Plans_2", "PeriodMonths IN (1, 12)");
            table.HasCheckConstraint("CK_Plans_3", "TripCredits > 0");
            table.HasCheckConstraint("CK_Plans_4", "PriceMinor >= 0");
            table.HasCheckConstraint("CK_Plans_5", "(IsRegistration = 1 AND AudienceRole IN ('Supplier','Agency') AND PeriodMonths IS NULL AND TripCredits IS NULL) OR (IsRegistration = 0 AND PeriodMonths IS NOT NULL AND TripCredits IS NULL) OR (IsRegistration = 0 AND AudienceRole = 'Traveler' AND PeriodMonths IS NULL AND TripCredits IS NOT NULL)");
        });

        entity.Property(e => e.PlanCode)
            .HasMaxLength(32)
            .IsUnicode(false);
        entity.Property(e => e.AudienceRole)
            .HasMaxLength(12)
            .IsUnicode(false);
        entity.Property(e => e.CurrencyCode)
            .HasMaxLength(3)
            .IsUnicode(false)
            .IsFixedLength();
        entity.Property(e => e.DisplayName).HasMaxLength(120);
        entity.Property(e => e.IsActive).HasDefaultValue(true);

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.Plans)
            .HasForeignKey(d => d.CurrencyCode)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Plans__CurrencyC__628FA481");
    }
}

