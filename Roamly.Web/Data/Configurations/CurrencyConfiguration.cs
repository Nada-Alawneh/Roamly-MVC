using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class CurrencyConfiguration : IEntityTypeConfiguration<Currency>
{
    public void Configure(EntityTypeBuilder<Currency> entity)
    {
        entity.HasKey(e => e.Code).HasName("PK__Currenci__A25C5AA6D51F2833");

        entity.ToTable("Currencies", "roamly", table =>
        {
            table.HasCheckConstraint("CK_Currencies_1", "MinorUnitDigits BETWEEN 0 AND 4");
        });

        entity.Property(e => e.Code)
            .HasMaxLength(3)
            .IsUnicode(false)
            .IsFixedLength();
    }
}
