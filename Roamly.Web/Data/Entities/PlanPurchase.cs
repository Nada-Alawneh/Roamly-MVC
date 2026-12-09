using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class PlanPurchase
{
    public Guid PurchaseId { get; set; }

    public DateTime? StartsUtc { get; set; }

    public DateTime? EndsUtc { get; set; }

    public short? CreditsRemaining { get; set; }

    public Guid AccountId { get; set; }

    public string PlanCode { get; set; } = null!;

    public string ChargeKind { get; set; } = null!;

    public string CurrencyCode { get; set; } = null!;

    public long AmountMinor { get; set; }

    public string Status { get; set; } = null!;

    public string? PaymentReference { get; set; }

    public DateTime CreatedUtc { get; set; }

    public DateTime? PaidUtc { get; set; }

    public virtual Account Account { get; set; } = null!;

    public virtual Currency CurrencyCodeNavigation { get; set; } = null!;

    public virtual Plan PlanCodeNavigation { get; set; } = null!;
}
