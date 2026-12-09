using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class TripPlanStopConfiguration : IEntityTypeConfiguration<TripPlanStop>
{
    public void Configure(EntityTypeBuilder<TripPlanStop> entity)
    {
        entity.HasKey(e => new { e.TripPlanId, e.StopNumber }).HasName("PK__TripPlan__C698E68E13CBA307");

        entity.ToTable("TripPlanStops", "roamly", table =>
        {
            table.HasCheckConstraint("CK_TripPlanStops_1", "StopNumber > 0");
            table.HasCheckConstraint("CK_TripPlanStops_2", "EndDate IS NULL OR StartDate IS NULL OR EndDate >= StartDate");
        });

        entity.HasOne(d => d.Place).WithMany(p => p.TripPlanStops)
            .HasForeignKey(d => d.PlaceId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__TripPlanS__Place__5F7E2DAC");

        entity.HasOne(d => d.TripPlan).WithMany(p => p.TripPlanStops)
            .HasForeignKey(d => d.TripPlanId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__TripPlanS__TripP__5D95E53A");
    }
}
