using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class PartnerProfile
{
    public Guid AccountId { get; set; }

    public string? ContactPhone { get; set; }

    public string? LicenseStorageKey { get; set; }

    public Guid? ReviewedBy { get; set; }

    public DateTime? ReviewedUtc { get; set; }

    public string? ReviewNote { get; set; }

    public string BusinessName { get; set; } = null!;

    public string RegistrationNumber { get; set; } = null!;

    public string ReviewStatus { get; set; } = null!;

    public DateTime? OnboardingCompletedUtc { get; set; }

    public DateTime SubmittedUtc { get; set; }

    public virtual Account Account { get; set; } = null!;

    public virtual ICollection<AgencyPackage> AgencyPackages { get; set; } = new List<AgencyPackage>();

    public virtual ICollection<CommunityPost> CommunityPosts { get; set; } = new List<CommunityPost>();

    public virtual ICollection<CoordinationRequest> CoordinationRequestAgencies { get; set; } = new List<CoordinationRequest>();

    public virtual ICollection<CoordinationRequest> CoordinationRequestSuppliers { get; set; } = new List<CoordinationRequest>();

    public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();

    public virtual Account? ReviewedByNavigation { get; set; }

    public virtual ICollection<SupplierService> SupplierServices { get; set; } = new List<SupplierService>();
}
