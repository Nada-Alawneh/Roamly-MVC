using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> entity)
    {
        entity.ToTable("Notifications", "roamly", table =>
        {
            table.HasTrigger("TR_Notifications_WorkflowEmail");
            table.HasCheckConstraint("CK_Notifications_Delivery", "Channel IN ('InApp','Email') AND Status IN ('Pending','Sent','Failed') AND ISJSON(PayloadJson) = 1 AND (Status <> 'Sent' OR SentUtc IS NOT NULL)");
        });
        entity.HasKey(row => row.Id);
        entity.Property(row => row.EventKey).HasMaxLength(120);
        entity.Property(row => row.Channel).HasMaxLength(10);
        entity.Property(row => row.Status).HasMaxLength(20);
        entity.Property(row => row.CreatedUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        entity.HasIndex(row => new { row.AccountId, row.EventKey, row.Channel }).IsUnique();
        entity.HasIndex(row => row.NextAttemptUtc).HasFilter("[NextAttemptUtc] IS NOT NULL");
        entity.HasOne<Account>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.NoAction);
    }
}
