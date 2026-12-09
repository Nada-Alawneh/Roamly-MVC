using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class TripPlanConfiguration : IEntityTypeConfiguration<TripPlan>
{
    public void Configure(EntityTypeBuilder<TripPlan> entity)
    {
        entity.HasKey(e => e.TripPlanId).HasName("PK__TripPlan__6F13E807D157DC42");

        entity.ToTable("TripPlans", "roamly", table =>
        {
            table.HasCheckConstraint("CK_TripPlans_1", "Origin IN ('Local','Inbound')");
            table.HasCheckConstraint("CK_TripPlans_2", "Travelers > 0");
            table.HasCheckConstraint("CK_TripPlans_3", "BudgetMinor >= 0");
            table.HasCheckConstraint("CK_TripPlans_4", "EndDate IS NULL OR StartDate IS NULL OR EndDate >= StartDate");
        });

        entity.Property(e => e.TripPlanId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.ArrivalDetails).HasMaxLength(200);
        entity.Property(e => e.CurrencyCode)
            .HasMaxLength(3)
            .IsUnicode(false)
            .IsFixedLength();
        entity.Property(e => e.Origin)
            .HasMaxLength(8)
            .IsUnicode(false)
            .HasDefaultValue("Local");
        entity.Property(e => e.Preferences).HasMaxLength(1200);
        entity.Property(e => e.SavedUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");
        entity.Property(e => e.Title).HasMaxLength(160);

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.TripPlans)
            .HasForeignKey(d => d.CurrencyCode)
            .HasConstraintName("FK__TripPlans__Curre__57DD0BE4");

        entity.HasOne(d => d.Traveler).WithMany(p => p.TripPlans)
            .HasForeignKey(d => d.TravelerId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__TripPlans__Trave__55F4C372");

        entity.HasMany(d => d.Categories).WithMany(p => p.TripPlans)
            .UsingEntity<Dictionary<string, object>>(
                "TripInterest",
                r => r.HasOne<Category>().WithMany()
                    .HasForeignKey("CategoryId")
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__TripInter__Categ__6442E2C9"),
                l => l.HasOne<TripPlan>().WithMany()
                    .HasForeignKey("TripPlanId")
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK__TripInter__TripP__634EBE90"),
                j =>
                {
                    j.HasKey("TripPlanId", "CategoryId").HasName("PK__TripInte__CE837BA7788A2BD7");
                    j.ToTable("TripInterests", "roamly");
                });
    }
}
