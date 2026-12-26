using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class ServiceOfferConfiguration : IEntityTypeConfiguration<ServiceOffer>
{
    public void Configure(EntityTypeBuilder<ServiceOffer> entity)
    {
        entity.ToTable("ServiceOffers", "roamly", table =>
        {
            table.HasCheckConstraint("CK_ServiceOffers_1", "PartySize > 0");
            table.HasCheckConstraint("CK_ServiceOffers_2", "TotalMinor > 0");
        });
        entity.HasKey(row => row.Id);
        entity.Property(row => row.Id).HasDefaultValueSql("(newsequentialid())");
        entity.Property(row => row.Note).HasMaxLength(1000);
        entity.Property(row => row.CreatedUtc).HasPrecision(3).HasDefaultValueSql("(sysutcdatetime())");
        entity.Property(row => row.ExpiresUtc).HasPrecision(3);
        entity.HasIndex(row => row.ConversationId);
        entity.HasOne<Conversation>().WithMany().HasForeignKey(row => row.ConversationId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<SupplierService>().WithMany().HasForeignKey(row => row.ServiceId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.TravelerId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Booking>().WithMany().HasForeignKey(row => row.BookingId).OnDelete(DeleteBehavior.NoAction);
    }
}
