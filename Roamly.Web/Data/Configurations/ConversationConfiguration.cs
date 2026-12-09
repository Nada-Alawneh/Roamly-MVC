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
            table.HasCheckConstraint("CK_Conversations_1", "ConversationKind IN ('ServiceInquiry','PackageInquiry','Coordination','Friends')");
            table.HasCheckConstraint("CK_Conversations_2", "(ConversationKind = 'ServiceInquiry' AND ServiceId IS NOT NULL AND PackageId IS NULL AND RequestId IS NULL) OR (ConversationKind = 'PackageInquiry' AND PackageId IS NOT NULL AND ServiceId IS NULL AND RequestId IS NULL) OR (ConversationKind = 'Coordination' AND RequestId IS NOT NULL AND ServiceId IS NULL AND PackageId IS NULL) OR (ConversationKind = 'Friends' AND ServiceId IS NULL AND PackageId IS NULL AND RequestId IS NULL)");
        });

        entity.HasIndex(e => new { e.ConversationId, e.PackageId }, "UQ__Conversa__1372DB2AECACF3E9").IsUnique().HasFilter(null);

        entity.Property(e => e.ConversationId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.ConversationKind)
            .HasMaxLength(16)
            .IsUnicode(false);
        entity.Property(e => e.PackageId).IsRequired();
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

