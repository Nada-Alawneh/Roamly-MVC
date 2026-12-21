using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class BookingRefundConfiguration : IEntityTypeConfiguration<BookingRefund>
{
    public void Configure(EntityTypeBuilder<BookingRefund> entity)
    {
        entity.ToTable("BookingRefunds", "roamly", table =>
        {
            table.HasCheckConstraint("CK_BookingRefunds_Amount", "AmountMinor > 0");
            table.HasCheckConstraint("CK_BookingRefunds_Decision",
                "(Status = 'Requested' AND ReviewedUtc IS NULL AND ReviewedById IS NULL AND Reference IS NULL) OR " +
                "(Status = 'Declined' AND ReviewedUtc IS NOT NULL AND ReviewedById IS NOT NULL AND Reference IS NULL) OR " +
                "(Status = 'Refunded' AND ReviewedUtc IS NOT NULL AND ReviewedById IS NOT NULL AND Reference IS NOT NULL)");
        });
        entity.HasOne(row => row.Booking).WithMany().HasForeignKey(row => row.BookingId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.RequestedById).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.ReviewedById).OnDelete(DeleteBehavior.NoAction);
    }
}
