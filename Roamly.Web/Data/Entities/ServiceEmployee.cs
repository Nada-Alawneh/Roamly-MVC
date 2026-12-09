using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class ServiceEmployee
{
    public Guid ServiceId { get; set; }

    public short BranchId { get; set; }

    public Guid EmployeeId { get; set; }

    public Guid SupplierId { get; set; }

    public virtual Employee Employee { get; set; } = null!;

    public virtual EmployeeBranch EmployeeBranch { get; set; } = null!;

    public virtual SupplierService SupplierService { get; set; } = null!;
}
