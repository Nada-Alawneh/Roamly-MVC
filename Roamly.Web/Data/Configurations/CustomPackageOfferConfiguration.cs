using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class CustomPackageOfferConfiguration : IEntityTypeConfiguration<CustomPackageOffer>
{
    public void Configure(EntityTypeBuilder<CustomPackageOffer> entity)
    {
        entity.HasKey(e => e.CustomOfferId).HasName("PK__CustomPa__54C00043EA8CD676");

        entity.ToTable("CustomPackageOffers", "roamly", table =>
        {
            table.HasTrigger("TR_CustomPackageOffers_Inbox");
            table.HasCheckConstraint("CK_CustomPackageOffers_1", "PartySize > 0");
            table.HasCheckConstraint("CK_CustomPackageOffers_2", "Origin IN ('Local','Inbound')");
            table.HasCheckConstraint("CK_CustomPackageOffers_3", "TotalMinor > 0");
            table.HasCheckConstraint("CK_CustomPackageOffers_4", "ISJSON(ProposedTermsJson) = 1");
            table.HasCheckConstraint("CK_CustomPackageOffers_5", "Status IN ('Offered','Accepted','Withdrawn','Expired')");
        });

        entity.HasIndex(e => new { e.CustomOfferId, e.PackageId, e.TravelerId }, "UQ__CustomPa__5E84FE22DF3BD71B").IsUnique();

        entity.Property(e => e.CustomOfferId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.CreatedUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");
        entity.Property(e => e.ExpiresUtc).HasPrecision(3);
        entity.Property(e => e.CurrencyCode)
            .HasMaxLength(3)
            .IsUnicode(false)
            .IsFixedLength();
        entity.Property(e => e.Origin)
            .HasMaxLength(12)
            .IsUnicode(false);
        entity.Property(e => e.Status)
            .HasMaxLength(12)
            .IsUnicode(false);

        entity.HasOne(d => d.CurrencyCodeNavigation).WithMany(p => p.CustomPackageOffers)
            .HasForeignKey(d => d.CurrencyCode)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__CustomPac__Curre__0D44F85C");

        entity.HasOne(d => d.Package).WithMany(p => p.CustomPackageOffers)
            .HasForeignKey(d => d.PackageId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__CustomPac__Packa__0A688BB1");

        entity.HasOne(d => d.Conversation).WithMany(p => p.CustomPackageOffers)

            .HasForeignKey(d => d.ConversationId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__CustomPackageOff__1209AD79");

        entity.HasOne(d => d.ConversationParticipant).WithMany(p => p.CustomPackageOffers)
            .HasForeignKey(d => new { d.ConversationId, d.TravelerId })
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__CustomPackageOff__12FDD1B2");
    }
}

