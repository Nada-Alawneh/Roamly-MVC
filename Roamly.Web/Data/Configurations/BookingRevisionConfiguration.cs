using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class BookingRevisionConfiguration : IEntityTypeConfiguration<BookingRevision>
{
    public void Configure(EntityTypeBuilder<BookingRevision> entity)
    {
        entity.ToTable("BookingRevisions", "roamly", table =>
        {
            table.HasTrigger("TR_BookingRevisions_Inbox");
            table.HasTrigger("TR_BookingRevisions_Decision");
            table.HasCheckConstraint("CK_BookingRevisions_Terms", "ISJSON(TermsJson) = 1");
            table.HasCheckConstraint("CK_BookingRevisions_Decision", "(Status = 'Pending' AND DecidedUtc IS NULL) OR (Status IN ('Accepted','Declined') AND DecidedUtc IS NOT NULL)");
        });
        entity.HasKey(row => row.Id);
        entity.Property(row => row.Reason).HasMaxLength(500);
        entity.Property(row => row.Status).HasMaxLength(20);
        entity.Property(row => row.CreatedUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        entity.Property(row => row.Version).IsRowVersion();
        entity.HasIndex(row => row.BookingId).IsUnique().HasFilter("Status = 'Pending'");
        entity.HasOne<Booking>().WithMany().HasForeignKey(row => row.BookingId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.ProposedById).OnDelete(DeleteBehavior.NoAction);
    }
}
