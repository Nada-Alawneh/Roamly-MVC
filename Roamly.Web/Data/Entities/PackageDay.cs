using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class PackageDay
{
    public Guid PackageId { get; set; }

    public short DayNumber { get; set; }

    public string Title { get; set; } = null!;

    public string Details { get; set; } = null!;

    public virtual ICollection<CoordinationRequest> CoordinationRequests { get; set; } = new List<CoordinationRequest>();

    public virtual AgencyPackage Package { get; set; } = null!;
}
