using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class BookingPayoutConfiguration : IEntityTypeConfiguration<BookingPayout>
{
    public void Configure(EntityTypeBuilder<BookingPayout> entity)
    {
        entity.ToTable("BookingPayouts", "roamly", table =>
        {
            table.HasTrigger("TR_BookingPayouts_Inbox");
            table.HasCheckConstraint("CK_BookingPayouts_Settlement", "AmountMinor > 0 AND Status IN ('Pending','Processing','Settled','Failed','Reversed','Cancelled') AND (Status NOT IN ('Settled','Reversed') OR (SettledUtc IS NOT NULL AND ProviderReference IS NOT NULL))");
        });
        entity.HasKey(row => row.Id);
        entity.Property(row => row.CurrencyCode).HasMaxLength(3).IsUnicode(false).IsFixedLength();
        entity.Property(row => row.Status).HasMaxLength(20);
        entity.Property(row => row.TransferKey).HasMaxLength(120);
        entity.Property(row => row.ProviderReference).HasMaxLength(160);
        entity.Property(row => row.CreatedUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        entity.HasIndex(row => row.TransferKey).IsUnique();
        entity.HasOne<Booking>().WithMany().HasForeignKey(row => row.BookingId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.BeneficiaryId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Currency>().WithMany().HasForeignKey(row => row.CurrencyCode).OnDelete(DeleteBehavior.NoAction);
    }
}
