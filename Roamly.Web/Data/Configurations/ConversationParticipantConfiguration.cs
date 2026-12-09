using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class ConversationParticipantConfiguration : IEntityTypeConfiguration<ConversationParticipant>
{
    public void Configure(EntityTypeBuilder<ConversationParticipant> entity)
    {
        entity.HasKey(e => new { e.ConversationId, e.AccountId }).HasName("PK__Conversa__B319022D2C98C526");

        entity.ToTable("ConversationParticipants", "roamly");

        entity.Property(e => e.HiddenUtc).HasPrecision(3);
        entity.Property(e => e.LastReadUtc).HasPrecision(3);

        entity.HasOne(d => d.Account).WithMany(p => p.ConversationParticipants)
            .HasForeignKey(d => d.AccountId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Conversat__Accou__00DF2177");

        entity.HasOne(d => d.Conversation).WithMany(p => p.ConversationParticipants)
            .HasForeignKey(d => d.ConversationId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Conversat__Conve__7FEAFD3E");
    }
}
