using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> entity)
    {
        entity.Property(e => e.IsSuspended).HasDefaultValue(false);

        entity.HasKey(e => e.AccountId).HasName("PK__Accounts__349DA5A6CF90B392");

        entity.ToTable("Accounts", "roamly", table =>
        {
            table.HasCheckConstraint("CK_Accounts_1", "PreferredLanguage IN ('ar','en')");
            table.HasCheckConstraint("CK_Accounts_2", "RoleCode IN ('Admin','Traveler','Supplier','Agency','Host')");
        });

        entity.HasIndex(e => e.NormalizedEmail, "UQ__Accounts__368B291A311C5084").IsUnique().HasFilter(null);

        entity.Property(e => e.AccountId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.AvatarStorageKey).HasMaxLength(450);
        entity.Property(e => e.CreatedUtc)
            .HasPrecision(3)
            .HasDefaultValueSql("(sysutcdatetime())");
        entity.Property(e => e.DisplayName).HasMaxLength(120);
        entity.Property(e => e.Email).HasMaxLength(254);
        entity.Property(e => e.FreePlanUsedUtc).HasPrecision(3);
        entity.Property(e => e.HomeLocation).HasMaxLength(120);
        entity.Property(e => e.NormalizedEmail)
            .HasMaxLength(254)
            .HasComputedColumnSql("(upper(ltrim(rtrim([Email]))))", true);
        entity.Property(e => e.Phone).HasMaxLength(32);
        entity.Property(e => e.PreferredCurrency)
            .HasMaxLength(3)
            .IsUnicode(false)
            .IsFixedLength();
        entity.Property(e => e.PreferredLanguage)
            .HasMaxLength(2)
            .IsUnicode(false)
            .HasDefaultValue("en")
            .IsFixedLength();
        entity.Property(e => e.RoleCode)
            .HasMaxLength(12)
            .IsUnicode(false);

        entity.HasOne(d => d.PreferredCurrencyNavigation).WithMany(p => p.Accounts)
            .HasForeignKey(d => d.PreferredCurrency)
            .HasConstraintName("FK__Accounts__Prefer__5165187F");
    }
}


