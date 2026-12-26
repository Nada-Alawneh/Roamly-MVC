using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class CoordinationRequest
{
    public Guid RequestId { get; set; }

    public Guid? ServiceId { get; set; }

    public string? RequestDetails { get; set; }

    public DateTime? SettledUtc { get; set; }

    public string? SettlementReference { get; set; }

    public Guid PackageId { get; set; }

    public Guid AgencyId { get; set; }

    public Guid SupplierId { get; set; }

    public int PlaceId { get; set; }

    public string Activity { get; set; } = null!;

    public DateTime ActivityLocalTime { get; set; }

    /// <summary>The whole group, or the most travelers the supplier can take when the price is for each traveler.</summary>
    public short GroupSize { get; set; }

    /// <summary>The quoted price is for each traveler, so the package can be booked many times until its seats are full.</summary>
    public bool PerPerson { get; set; }

    public long? BudgetMinor { get; set; }

    public string CurrencyCode { get; set; } = null!;

    public string Status { get; set; } = null!;

    public long? QuotedMinor { get; set; }

    public DateTime? QuoteExpiresUtc { get; set; }

    public string? Reason { get; set; }

    public short? AttachedDayNumber { get; set; }

    public virtual PartnerProfile Agency { get; set; } = null!;

    public virtual AgencyPackage AgencyPackage { get; set; } = null!;

    public virtual ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();

    public virtual Currency CurrencyCodeNavigation { get; set; } = null!;

    public virtual PackageDay? PackageDay { get; set; }

    public virtual Place Place { get; set; } = null!;

    public virtual PartnerProfile Supplier { get; set; } = null!;

    public virtual SupplierService? SupplierService { get; set; }

    /// <summary>When the record was added, so lists show the newest first. Empty for records made before it was kept.</summary>
    public DateTime? CreatedUtc { get; set; }
}
