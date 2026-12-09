using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class PackageStop
{
    public Guid PackageId { get; set; }

    public short StopNumber { get; set; }

    public int PlaceId { get; set; }

    public virtual AgencyPackage Package { get; set; } = null!;

    public virtual Place Place { get; set; } = null!;
}
