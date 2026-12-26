using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class HostingRequestConfiguration : IEntityTypeConfiguration<HostingRequest>
{
    public void Configure(EntityTypeBuilder<HostingRequest> entity)
    {
        entity.Property(row => row.CreatedUtc).HasPrecision(3).HasDefaultValueSql("(sysutcdatetime())");
        entity.ToTable("HostingRequests", "roamly", table =>
        {
            table.HasTrigger("TR_HostingRequests_Inbox");
            table.HasTrigger("TR_HostingRequests_Decision");
            table.HasCheckConstraint("CK_HostingRequests_Terms", "PartySize > 0 AND FeeMinor >= 0 AND SupplierId <> HostId");
            table.HasCheckConstraint("CK_HostingRequests_Decision", "(Status = 'Pending' AND DecisionUtc IS NULL) OR (Status = 'Accepted' AND DecisionUtc IS NOT NULL) OR (Status = 'Rejected' AND DecisionUtc IS NOT NULL AND LEN(TRIM(ISNULL(DecisionReason, ''))) > 0)");
        });
        entity.HasKey(row => row.Id);
        entity.Property(row => row.Dish).HasMaxLength(160);
        entity.Property(row => row.DietaryNotes).HasMaxLength(500);
        entity.Property(row => row.PrivateMeetingDetails).HasMaxLength(500);
        entity.Property(row => row.CurrencyCode).HasMaxLength(3).IsUnicode(false).IsFixedLength();
        entity.Property(row => row.Status).HasMaxLength(20);
        entity.Property(row => row.DecisionReason).HasMaxLength(500);
        entity.Property(row => row.Version).IsRowVersion();
        entity.HasIndex(row => new { row.HostId, row.StartsUtc });
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.SupplierId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.HostId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Place>().WithMany().HasForeignKey(row => row.PlaceId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Currency>().WithMany().HasForeignKey(row => row.CurrencyCode).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<SupplierService>().WithMany().HasForeignKey(row => new { row.ServiceId, row.SupplierId }).HasPrincipalKey(row => new { row.ServiceId, row.SupplierId }).OnDelete(DeleteBehavior.NoAction);
    }
}
