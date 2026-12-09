using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class TripPlanDayConfiguration : IEntityTypeConfiguration<TripPlanDay>
{
    public void Configure(EntityTypeBuilder<TripPlanDay> entity)
    {
        entity.HasKey(e => new { e.TripPlanId, e.DayNumber }).HasName("PK__TripPlan__9E3C3F628832684C");

        entity.ToTable("TripPlanDays", "roamly", table =>
        {
            table.HasCheckConstraint("CK_TripPlanDays_1", "DayNumber > 0");
        });

        entity.Property(e => e.Details).HasMaxLength(3000);
        entity.Property(e => e.Title).HasMaxLength(160);

        entity.HasOne(d => d.TripPlan).WithMany(p => p.TripPlanDays)
            .HasForeignKey(d => d.TripPlanId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__TripPlanD__TripP__671F4F74");
    }
}
