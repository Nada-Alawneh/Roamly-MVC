using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class ServiceBranch
{
    public short BranchId { get; set; }

    public byte CategoryId { get; set; }

    public string Code { get; set; } = null!;

    public string EnglishName { get; set; } = null!;

    public string ArabicName { get; set; } = null!;

    public virtual Category Category { get; set; } = null!;

    public virtual ICollection<EmployeeBranch> EmployeeBranches { get; set; } = new List<EmployeeBranch>();

    public virtual ICollection<SupplierService> SupplierServices { get; set; } = new List<SupplierService>();
}
