using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class Booking
{
    public Guid BookingId { get; set; }

    public string PaymentMode { get; set; } = null!;

    public DateTime? PaymentExpiresUtc { get; set; }

    public DateTime? PayoutPaidUtc { get; set; }

    public string? PayoutReference { get; set; }

    public Guid? ServiceId { get; set; }

    public Guid? PackageId { get; set; }

    public Guid? CustomOfferId { get; set; }

    public Guid PartnerId { get; set; }

    public Guid TravelerId { get; set; }

    public DateOnly ServiceDate { get; set; }

    public short PartySize { get; set; }

    public string Status { get; set; } = null!;

    public string OfferTitle { get; set; } = null!;

    public string TermsSnapshotJson { get; set; } = null!;

    public string CurrencyCode { get; set; } = null!;

    public long GrossMinor { get; set; }

    public short CommissionBasisPoints { get; set; }

    public long? CommissionMinor { get; set; }

    public long? PartnerDueMinor { get; set; }

    public DateTime CreatedUtc { get; set; }

    public DateTime? ConfirmedUtc { get; set; }

    public virtual AgencyPackage? AgencyPackage { get; set; }

    public virtual CommunityPost? CommunityPost { get; set; }

    public virtual Currency CurrencyCodeNavigation { get; set; } = null!;

    public virtual CustomPackageOffer? CustomPackageOffer { get; set; }

    public virtual ICollection<PaymentShare> PaymentShares { get; set; } = new List<PaymentShare>();

    public virtual SupplierService? SupplierService { get; set; }

    public virtual Account Traveler { get; set; } = null!;
}
