using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class Currency
{
    public string Code { get; set; } = null!;

    public byte MinorUnitDigits { get; set; }

    public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();

    public virtual ICollection<AgencyPackage> AgencyPackages { get; set; } = new List<AgencyPackage>();

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual ICollection<CoordinationRequest> CoordinationRequests { get; set; } = new List<CoordinationRequest>();

    public virtual ICollection<CustomPackageOffer> CustomPackageOffers { get; set; } = new List<CustomPackageOffer>();

    public virtual ICollection<PlanPurchase> PlanPurchases { get; set; } = new List<PlanPurchase>();

    public virtual ICollection<Plan> Plans { get; set; } = new List<Plan>();

    public virtual ICollection<SupplierService> SupplierServices { get; set; } = new List<SupplierService>();

    public virtual ICollection<TripPlan> TripPlans { get; set; } = new List<TripPlan>();
}
