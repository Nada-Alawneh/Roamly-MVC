using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data.Configurations;

public sealed class ServiceEmployeeConfiguration : IEntityTypeConfiguration<ServiceEmployee>
{
    public void Configure(EntityTypeBuilder<ServiceEmployee> entity)
    {
        entity.HasKey(e => new { e.ServiceId, e.EmployeeId }).HasName("PK__ServiceE__C2B6B4FBE123F02F");

        entity.ToTable("ServiceEmployees", "roamly");

        entity.HasOne(d => d.EmployeeBranch).WithMany(p => p.ServiceEmployees)
            .HasForeignKey(d => new { d.EmployeeId, d.BranchId })
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__ServiceEmployees__17F790F9");

        entity.HasOne(d => d.Employee).WithMany(p => p.ServiceEmployees)
            .HasPrincipalKey(p => new { p.EmployeeId, p.SupplierId })
            .HasForeignKey(d => new { d.EmployeeId, d.SupplierId })
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__ServiceEmployees__18EBB532");

        entity.HasOne(d => d.SupplierService).WithMany(p => p.ServiceEmployees)
            .HasPrincipalKey(p => new { p.ServiceId, p.BranchId, p.SupplierId })
            .HasForeignKey(d => new { d.ServiceId, d.BranchId, d.SupplierId })
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK__ServiceEmployees__17036CC0");
    }
}
