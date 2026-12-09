using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class TripPlanStop
{
    public Guid TripPlanId { get; set; }

    public short StopNumber { get; set; }

    public int PlaceId { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public virtual Place Place { get; set; } = null!;

    public virtual TripPlan TripPlan { get; set; } = null!;
}
