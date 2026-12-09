using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class ServiceBranchConfiguration : IEntityTypeConfiguration<ServiceBranch>
{
    public void Configure(EntityTypeBuilder<ServiceBranch> entity)
    {
        entity.HasKey(e => e.BranchId).HasName("PK__ServiceB__A1682FC5F50D3294");

        entity.ToTable("ServiceBranches", "roamly");

        entity.HasIndex(e => e.Code, "UQ__ServiceB__A25C5AA78B8899AA").IsUnique();

        entity.Property(e => e.BranchId).ValueGeneratedNever();
        entity.Property(e => e.ArabicName).HasMaxLength(120);
        entity.Property(e => e.Code)
            .HasMaxLength(24)
            .IsUnicode(false);
        entity.Property(e => e.EnglishName).HasMaxLength(120);

        entity.HasOne(d => d.Category).WithMany(p => p.ServiceBranches)
            .HasForeignKey(d => d.CategoryId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__ServiceBr__Categ__778AC167");
    }
}
