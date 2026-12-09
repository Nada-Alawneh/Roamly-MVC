using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class Place
{
    public int PlaceId { get; set; }

    public string Slug { get; set; } = null!;

    public string EnglishName { get; set; } = null!;

    public string ArabicName { get; set; } = null!;

    public string? Governorate { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<AgencyPackage> AgencyPackages { get; set; } = new List<AgencyPackage>();

    public virtual ICollection<CommunityPost> CommunityPosts { get; set; } = new List<CommunityPost>();

    public virtual ICollection<CoordinationRequest> CoordinationRequests { get; set; } = new List<CoordinationRequest>();

    public virtual ICollection<PackageStop> PackageStops { get; set; } = new List<PackageStop>();

    public virtual ICollection<SupplierService> SupplierServices { get; set; } = new List<SupplierService>();

    public virtual ICollection<TripPlanStop> TripPlanStops { get; set; } = new List<TripPlanStop>();
}
