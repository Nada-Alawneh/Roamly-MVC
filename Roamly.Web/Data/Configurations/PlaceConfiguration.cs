using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class PlaceConfiguration : IEntityTypeConfiguration<Place>
{
    public void Configure(EntityTypeBuilder<Place> entity)
    {
        entity.HasKey(e => e.PlaceId).HasName("PK__Places__D5222B6E612E7185");

        entity.ToTable("Places", "roamly");

        entity.HasIndex(e => e.Slug, "UQ__Places__BC7B5FB67D800B35").IsUnique();

        entity.Property(e => e.ArabicName).HasMaxLength(120);
        entity.Property(e => e.EnglishName).HasMaxLength(120);
        entity.Property(e => e.Governorate).HasMaxLength(80);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.Slug)
            .HasMaxLength(80)
            .IsUnicode(false);
    }
}
