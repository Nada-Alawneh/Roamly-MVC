using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class CustomPackageOffer
{
    public Guid CustomOfferId { get; set; }

    public Guid ConversationId { get; set; }

    public Guid PackageId { get; set; }

    public Guid TravelerId { get; set; }

    public short PartySize { get; set; }

    public string Origin { get; set; } = null!;

    public string CurrencyCode { get; set; } = null!;

    public long TotalMinor { get; set; }

    public string ProposedTermsJson { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime CreatedUtc { get; set; }
    public DateTime? ExpiresUtc { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual Conversation Conversation { get; set; } = null!;

    public virtual ConversationParticipant ConversationParticipant { get; set; } = null!;

    public virtual Currency CurrencyCodeNavigation { get; set; } = null!;

    public virtual AgencyPackage Package { get; set; } = null!;
}
