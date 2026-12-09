using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> entity)
    {
        entity.HasKey(e => e.CategoryId).HasName("PK__Categori__19093A0BD6505BC6");

        entity.ToTable("Categories", "roamly");

        entity.HasIndex(e => e.Code, "UQ__Categori__A25C5AA73B8A3236").IsUnique();

        entity.Property(e => e.ArabicName).HasMaxLength(100);
        entity.Property(e => e.Code)
            .HasMaxLength(20)
            .IsUnicode(false);
        entity.Property(e => e.EnglishName).HasMaxLength(100);
    }
}
