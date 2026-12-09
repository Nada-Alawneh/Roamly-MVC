using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class TripPlanShareConfiguration : IEntityTypeConfiguration<TripPlanShare>
{
    public void Configure(EntityTypeBuilder<TripPlanShare> entity)
    {
        entity.HasKey(e => new { e.TripPlanId, e.TravelerId }).HasName("PK__TripPlan__F97C3BCAAEDCF527");

        entity.ToTable("TripPlanShares", "roamly", table =>
        {
            table.HasCheckConstraint("CK_TripPlanShares_1", "Response IN ('Accepted','Declined')");
        });

        entity.Property(e => e.Response)
            .HasMaxLength(10)
            .IsUnicode(false);

        entity.HasOne(d => d.Traveler).WithMany(p => p.TripPlanShares)
            .HasForeignKey(d => d.TravelerId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__TripPlanS__Trave__72910220");

        entity.HasOne(d => d.TripPlan).WithMany(p => p.TripPlanShares)
            .HasForeignKey(d => d.TripPlanId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__TripPlanS__TripP__719CDDE7");
    }
}
