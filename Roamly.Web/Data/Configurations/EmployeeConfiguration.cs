using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> entity)
    {
        entity.HasKey(e => e.EmployeeId).HasName("PK__Employee__7AD04F11987FD57F");

        entity.ToTable("Employees", "roamly");

        entity.HasIndex(e => new { e.EmployeeId, e.SupplierId }, "UQ__Employee__2E6E297B1D2B8CB7").IsUnique();

        entity.Property(e => e.EmployeeId).HasDefaultValueSql("(newsequentialid())");
        entity.Property(e => e.DisplayName).HasMaxLength(120);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.LanguageCodes).HasMaxLength(500);
        entity.Property(e => e.QualificationStorageKey).HasMaxLength(450);
        entity.Property(e => e.WorkEmail).HasMaxLength(254);
        entity.Property(e => e.WorkPhone).HasMaxLength(32);

        entity.HasOne(d => d.Supplier).WithMany(p => p.Employees)
            .HasForeignKey(d => d.SupplierId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__Employees__Suppl__00200768");
    }
}
