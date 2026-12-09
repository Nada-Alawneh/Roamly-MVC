using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class TripPlanShare
{
    public Guid TripPlanId { get; set; }

    public Guid TravelerId { get; set; }

    public string? Response { get; set; }

    public virtual Account Traveler { get; set; } = null!;

    public virtual TripPlan TripPlan { get; set; } = null!;
}
