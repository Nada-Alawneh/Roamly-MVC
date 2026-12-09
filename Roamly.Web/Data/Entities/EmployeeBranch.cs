using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class EmployeeBranch
{
    public Guid EmployeeId { get; set; }

    public short BranchId { get; set; }

    public virtual ServiceBranch Branch { get; set; } = null!;

    public virtual Employee Employee { get; set; } = null!;

    public virtual ICollection<ServiceEmployee> ServiceEmployees { get; set; } = new List<ServiceEmployee>();
}
