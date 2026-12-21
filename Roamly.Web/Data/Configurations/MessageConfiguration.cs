using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> entity)
    {
        entity.HasKey(e => e.MessageId).HasName("PK__Messages__C87C0C9C8A737382");

        entity.ToTable("Messages", "roamly", table =>
        {
            table.HasTrigger("TR_Messages_Inbox");
            table.HasCheckConstraint("CK_Messages_1", "LEN(TRIM(Body)) > 0");
        });

        entity.HasIndex(e => new { e.ConversationId, e.SentUtc }, "IX_Messages_Thread");

        entity.Property(e => e.Body).HasMaxLength(2000);
        entity.Property(e => e.SentUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(d => d.ConversationParticipant).WithMany(p => p.Messages)
            .HasForeignKey(d => new { d.ConversationId, d.SenderId })
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Messages__04AFB25B");
    }
}
