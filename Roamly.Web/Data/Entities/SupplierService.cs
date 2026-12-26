using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class SupplierService
{
    public Guid ServiceId { get; set; }

    public Guid SupplierId { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public short BranchId { get; set; }

    public int PlaceId { get; set; }

    public string PricingUnit { get; set; } = null!;

    public short? Capacity { get; set; }

    public string CurrencyCode { get; set; } = null!;

    public long PriceMinor { get; set; }

    public string Status { get; set; } = null!;

    public string? HostName { get; set; }

    public string? HeritageDish { get; set; }
    public string? AvailabilityNotes { get; set; }

    public DateTime UpdatedUtc { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual ServiceBranch Branch { get; set; } = null!;

    public virtual ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();

    public virtual ICollection<CoordinationRequest> CoordinationRequests { get; set; } = new List<CoordinationRequest>();

    public virtual Currency CurrencyCodeNavigation { get; set; } = null!;

    public virtual ICollection<OfferMedium> OfferMedia { get; set; } = new List<OfferMedium>();

    public virtual Place Place { get; set; } = null!;


    public virtual PartnerProfile Supplier { get; set; } = null!;

    /// <summary>When the record was added, so lists show the newest first. Empty for records made before it was kept.</summary>
    public DateTime? CreatedUtc { get; set; }
}
