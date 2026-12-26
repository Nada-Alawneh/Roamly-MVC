using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class AgencyPackage
{
    public Guid PackageId { get; set; }

    public Guid AgencyId { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public int PlaceId { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public short? Capacity { get; set; }

    public string? Audience { get; set; }

    public string? MeetingPoint { get; set; }

    public string? EndPoint { get; set; }

    public string? Accommodation { get; set; }

    public string? Transport { get; set; }

    public string? Includes { get; set; }

    public string? Excludes { get; set; }

    public string? CancellationTerms { get; set; }

    public string CurrencyCode { get; set; } = null!;

    public long PriceMinor { get; set; }

    public long? HotelCostMinor { get; set; }

    public long? TransportCostMinor { get; set; }

    public long? OtherCostMinor { get; set; }

    public string Status { get; set; } = null!;

    public DateTime UpdatedUtc { get; set; }

    public virtual PartnerProfile Agency { get; set; } = null!;

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();

    public virtual ICollection<CoordinationRequest> CoordinationRequests { get; set; } = new List<CoordinationRequest>();

    public virtual Currency CurrencyCodeNavigation { get; set; } = null!;

    public virtual ICollection<CustomPackageOffer> CustomPackageOffers { get; set; } = new List<CustomPackageOffer>();

    public virtual ICollection<OfferMedium> OfferMedia { get; set; } = new List<OfferMedium>();

    public virtual ICollection<PackageDay> PackageDays { get; set; } = new List<PackageDay>();

    public virtual ICollection<PackageStop> PackageStops { get; set; } = new List<PackageStop>();

    public virtual Place Place { get; set; } = null!;

    public virtual ICollection<Category> Categories { get; set; } = new List<Category>();

    /// <summary>When the record was added, so lists show the newest first. Empty for records made before it was kept.</summary>
    public DateTime? CreatedUtc { get; set; }
}
