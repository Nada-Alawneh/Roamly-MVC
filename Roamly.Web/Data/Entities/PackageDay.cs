using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class PackageDay
{
    public Guid PackageId { get; set; }

    public short DayNumber { get; set; }

    public string Title { get; set; } = null!;

    public string Details { get; set; } = null!;
    public int? DestinationId { get; set; }
    public string? TransportDetails { get; set; }
    public string? Meals { get; set; }
    public string? HotelName { get; set; }
    public string? HotelReference { get; set; }
    public short? Rooms { get; set; }
    /// <summary>What the hotel asked for one room for this night, in thousandths of a dinar.</summary>
    public long? HotelRateMinor { get; set; }

    public virtual ICollection<CoordinationRequest> CoordinationRequests { get; set; } = new List<CoordinationRequest>();

    public virtual AgencyPackage Package { get; set; } = null!;
}
