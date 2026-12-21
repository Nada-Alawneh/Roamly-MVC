using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class AccountReviewConfiguration : IEntityTypeConfiguration<AccountReview>
{
    public void Configure(EntityTypeBuilder<AccountReview> entity)
    {
        entity.ToTable("AccountReviews", "roamly", table =>
        {
            table.HasCheckConstraint("CK_AccountReviews_Decision", "(Status = 'Pending' AND ReviewerId IS NULL AND DecidedUtc IS NULL) OR (Status IN ('Approved','Rejected') AND ReviewerId IS NOT NULL AND DecidedUtc IS NOT NULL AND (Status <> 'Rejected' OR LEN(TRIM(ISNULL(Reason, ''))) > 0))");
        });
        entity.HasKey(row => row.Id);
        entity.Property(row => row.Status).HasMaxLength(20);
        entity.Property(row => row.Reason).HasMaxLength(500);
        entity.Property(row => row.CreatedUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        entity.HasIndex(row => row.AccountId).IsUnique().HasFilter("Status = 'Pending'");
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.ReviewerId).OnDelete(DeleteBehavior.NoAction);
    }
}
