using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class LocalHostProfileConfiguration : IEntityTypeConfiguration<LocalHostProfile>
{
    public void Configure(EntityTypeBuilder<LocalHostProfile> entity)
    {
        entity.ToTable("LocalHostProfiles", "roamly", table =>
        {
        });
        entity.HasKey(row => row.Id);
        entity.Property(row => row.Id).ValueGeneratedNever();
        entity.Property(row => row.TraditionalDishes).HasMaxLength(1000);
        entity.Property(row => row.ProfileNotes).HasMaxLength(1000);
        entity.Property(row => row.AcceptingRequests).HasDefaultValue(true).HasSentinel(true);
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.Id).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Place>().WithMany().HasForeignKey(row => row.PlaceId).OnDelete(DeleteBehavior.NoAction);
    }
}
