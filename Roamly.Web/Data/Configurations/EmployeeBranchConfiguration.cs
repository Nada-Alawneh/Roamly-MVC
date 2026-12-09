using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class EmployeeBranchConfiguration : IEntityTypeConfiguration<EmployeeBranch>
{
    public void Configure(EntityTypeBuilder<EmployeeBranch> entity)
    {
        entity.HasKey(e => new { e.EmployeeId, e.BranchId }).HasName("PK__Employee__30C6CDEDCE84347D");

        entity.ToTable("EmployeeBranches", "roamly");

        entity.HasOne(d => d.Branch).WithMany(p => p.EmployeeBranches)
            .HasForeignKey(d => d.BranchId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__EmployeeB__Branc__04E4BC85");

        entity.HasOne(d => d.Employee).WithMany(p => p.EmployeeBranches)
            .HasForeignKey(d => d.EmployeeId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__EmployeeB__Emplo__03F0984C");
    }
}
