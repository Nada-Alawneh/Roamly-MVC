using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class OfferMedium
{
    public long MediaId { get; set; }

    public Guid? ServiceId { get; set; }

    public Guid? PackageId { get; set; }

    public string MediaKind { get; set; } = null!;

    public string StorageKey { get; set; } = null!;

    public short SortOrder { get; set; }

    public virtual AgencyPackage? Package { get; set; }

    public virtual SupplierService? Service { get; set; }
}
