using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class Plan
{
    public string PlanCode { get; set; } = null!;

    public string AudienceRole { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public byte? PeriodMonths { get; set; }

    public short? TripCredits { get; set; }

    public bool IsRegistration { get; set; }

    public string CurrencyCode { get; set; } = null!;

    public long PriceMinor { get; set; }

    public bool IsActive { get; set; }

    public virtual Currency CurrencyCodeNavigation { get; set; } = null!;

    public virtual ICollection<PlanPurchase> PlanPurchases { get; set; } = new List<PlanPurchase>();
}
