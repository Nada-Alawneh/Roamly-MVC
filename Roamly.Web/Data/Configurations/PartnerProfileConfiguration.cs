using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class PartnerProfileConfiguration : IEntityTypeConfiguration<PartnerProfile>
{
    public void Configure(EntityTypeBuilder<PartnerProfile> entity)
    {
        entity.HasKey(e => e.AccountId).HasName("PK__PartnerP__349DA5A6EE7619DC");

        entity.ToTable("PartnerProfiles", "roamly", table =>
        {
            table.HasCheckConstraint("CK_PartnerProfiles_1", "ReviewStatus IN ('Pending','NeedsInformation','Approved','Rejected')");
            table.HasCheckConstraint("CK_PartnerProfiles_2", "OnboardingCompletedUtc IS NULL OR ReviewStatus = 'Approved'");
        });

        entity.Property(e => e.AccountId).ValueGeneratedNever();
        entity.Property(e => e.BusinessName).HasMaxLength(160);
        entity.Property(e => e.ContactPhone).HasMaxLength(32);
        entity.Property(e => e.LicenseStorageKey).HasMaxLength(450);
        entity.Property(e => e.OnboardingCompletedUtc).HasPrecision(3);
        entity.Property(e => e.RegistrationNumber).HasMaxLength(100);
        entity.Property(e => e.ReviewNote).HasMaxLength(500);
        entity.Property(e => e.ReviewStatus)
            .HasMaxLength(20)
            .IsUnicode(false)
            .HasDefaultValue("Pending");
        entity.Property(e => e.ReviewedUtc).HasPrecision(3);
        entity.Property(e => e.SubmittedUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(d => d.Account).WithOne(p => p.PartnerProfileAccount)
            .HasForeignKey<PartnerProfile>(d => d.AccountId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__PartnerPr__Accou__571DF1D5");

        entity.HasOne(d => d.ReviewedByNavigation).WithMany(p => p.PartnerProfileReviewedByNavigations)
            .HasForeignKey(d => d.ReviewedBy)
            .HasConstraintName("FK__PartnerPr__Revie__5812160E");
    }
}
