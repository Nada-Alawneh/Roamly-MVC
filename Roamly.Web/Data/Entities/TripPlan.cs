using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class TripPlan
{
    public Guid TripPlanId { get; set; }

    public string Origin { get; set; } = null!;

    public string? ArrivalDetails { get; set; }

    public string? Preferences { get; set; }

    public Guid TravelerId { get; set; }

    public string Title { get; set; } = null!;

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public short Travelers { get; set; }

    public string? CurrencyCode { get; set; }

    public long? BudgetMinor { get; set; }

    public DateTime SavedUtc { get; set; }

    public virtual Currency? CurrencyCodeNavigation { get; set; }

    public virtual Account Traveler { get; set; } = null!;

    public virtual ICollection<TripPlanDay> TripPlanDays { get; set; } = new List<TripPlanDay>();

    public virtual ICollection<TripPlanShare> TripPlanShares { get; set; } = new List<TripPlanShare>();

    public virtual ICollection<TripPlanStop> TripPlanStops { get; set; } = new List<TripPlanStop>();

    public virtual ICollection<Category> Categories { get; set; } = new List<Category>();
}
