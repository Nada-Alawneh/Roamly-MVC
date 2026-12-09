using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class Category
{
    public byte CategoryId { get; set; }

    public string Code { get; set; } = null!;

    public string EnglishName { get; set; } = null!;

    public string ArabicName { get; set; } = null!;

    public virtual ICollection<ServiceBranch> ServiceBranches { get; set; } = new List<ServiceBranch>();

    public virtual ICollection<AgencyPackage> Packages { get; set; } = new List<AgencyPackage>();

    public virtual ICollection<TripPlan> TripPlans { get; set; } = new List<TripPlan>();
}
