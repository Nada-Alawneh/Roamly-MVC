using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class TravelerContinuationConfiguration : IEntityTypeConfiguration<TravelerContinuation>
{
    public void Configure(EntityTypeBuilder<TravelerContinuation> entity)
    {
        entity.ToTable("TravelerContinuations", "roamly", table =>
        {
            table.HasCheckConstraint("CK_TravelerContinuations_Action", "Action IN ('SavePlan','StartChat','BookService','BookPackage') AND ISJSON(PayloadJson) = 1");
            table.HasCheckConstraint("CK_TravelerContinuations_Expiry", "ExpiresUtc > CreatedUtc AND (ConsumedUtc IS NULL OR (TravelerId IS NOT NULL AND ConsumedUtc >= CreatedUtc AND ConsumedUtc <= ExpiresUtc))");
        });
        entity.HasKey(row => row.Id);
        entity.Property(row => row.Action).HasMaxLength(20);
        entity.Property(row => row.CreatedUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        entity.HasIndex(row => row.ExpiresUtc);
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.TravelerId).OnDelete(DeleteBehavior.NoAction);
    }
}
