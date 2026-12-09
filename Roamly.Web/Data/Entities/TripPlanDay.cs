using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class TripPlanDay
{
    public Guid TripPlanId { get; set; }

    public short DayNumber { get; set; }

    public string Title { get; set; } = null!;

    public string Details { get; set; } = null!;

    public virtual TripPlan TripPlan { get; set; } = null!;
}
