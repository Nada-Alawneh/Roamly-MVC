using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class PaymentShare
{
    public Guid ShareId { get; set; }

    public Guid BookingId { get; set; }

    public Guid PayerId { get; set; }

    public long AmountMinor { get; set; }

    public string? ProviderCode { get; set; }

    public string? ProviderReference { get; set; }

    public DateTime? PaidUtc { get; set; }

    public virtual Booking Booking { get; set; } = null!;

    public virtual Account Payer { get; set; } = null!;
}
