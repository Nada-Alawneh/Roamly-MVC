using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class Employee
{
    public Guid EmployeeId { get; set; }

    public string? WorkEmail { get; set; }

    public string? WorkPhone { get; set; }

    public string? QualificationStorageKey { get; set; }

    public string? LanguageCodes { get; set; }

    public Guid SupplierId { get; set; }

    public string DisplayName { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual ICollection<EmployeeBranch> EmployeeBranches { get; set; } = new List<EmployeeBranch>();

    public virtual ICollection<ServiceEmployee> ServiceEmployees { get; set; } = new List<ServiceEmployee>();

    public virtual PartnerProfile Supplier { get; set; } = null!;
}
