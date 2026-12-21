using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> entity)
    {
        entity.HasKey(e => e.ConversationId).HasName("PK__Conversa__C050D877EB6C0758");

        entity.ToTable("Conversations", "roamly", table =>
        {
            table.HasCheckConstraint("CK_Conversations_1", "ConversationKind IN ('ServiceInquiry','PackageInquiry','Coordination','Friends','HostRequest','AccountReview')");
            table.HasCheckConstraint("CK_Conversations_2", "(ConversationKind = 'ServiceInquiry' AND ServiceId IS NOT NULL AND PackageId IS NULL AND RequestId IS NULL AND HostingRequestId IS NULL AND AccountReviewId IS NULL) OR (ConversationKind = 'PackageInquiry' AND ServiceId IS NULL AND PackageId IS NOT NULL AND RequestId IS NULL AND HostingRequestId IS NULL AND AccountReviewId IS NULL) OR (ConversationKind = 'Coordination' AND ServiceId IS NULL AND PackageId IS NULL AND RequestId IS NOT NULL AND HostingRequestId IS NULL AND AccountReviewId IS NULL) OR (ConversationKind = 'HostRequest' AND ServiceId IS NULL AND PackageId IS NULL AND RequestId IS NULL AND HostingRequestId IS NOT NULL AND AccountReviewId IS NULL) OR (ConversationKind = 'AccountReview' AND ServiceId IS NULL AND PackageId IS NULL AND RequestId IS NULL AND HostingRequestId IS NULL AND AccountReviewId IS NOT NULL) OR (ConversationKind = 'Friends' AND ServiceId IS NULL AND PackageId IS NULL AND RequestId IS NULL AND HostingRequestId IS NULL AND AccountReviewId IS NULL)");
        });

        entity.HasIndex(e => new { e.ConversationId, e.PackageId }, "UQ__Conversa__1372DB2AECACF3E9").IsUnique().HasFilter(null);

        entity.Property(e => e.ConversationId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.ConversationKind)
            .HasMaxLength(16)
            .IsUnicode(false);
        entity.HasOne<HostingRequest>().WithMany().HasForeignKey(row => row.HostingRequestId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<AccountReview>().WithMany().HasForeignKey(row => row.AccountReviewId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(row => row.HostingRequestId).IsUnique().HasFilter("[HostingRequestId] IS NOT NULL");
        entity.HasIndex(row => row.AccountReviewId).IsUnique().HasFilter("[AccountReviewId] IS NOT NULL");
        entity.Property(e => e.StartedUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(d => d.Package).WithMany(p => p.Conversations)
            .HasForeignKey(d => d.PackageId)
            .HasConstraintName("FK__Conversat__Packa__7A3223E8");

        entity.HasOne(d => d.Request).WithMany(p => p.Conversations)
            .HasForeignKey(d => d.RequestId)
            .HasConstraintName("FK__Conversat__Reque__7B264821");

        entity.HasOne(d => d.Service).WithMany(p => p.Conversations)
            .HasForeignKey(d => d.ServiceId)
            .HasConstraintName("FK__Conversat__Servi__793DFFAF");
    }
}

