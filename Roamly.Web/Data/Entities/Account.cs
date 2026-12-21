using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class Account
{
    public Guid AccountId { get; set; }

    public string? Phone { get; set; }

    public string? HomeLocation { get; set; }

    public string? AvatarStorageKey { get; set; }

    public string PreferredLanguage { get; set; } = null!;

    public string? PreferredCurrency { get; set; }

    public DateTime? FreePlanUsedUtc { get; set; }

    public string DisplayName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? NormalizedEmail { get; set; }

    public string RoleCode { get; set; } = null!;

    public bool IsSuspended { get; set; }

    public DateTime CreatedUtc { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual ICollection<CommunityComment> CommunityComments { get; set; } = new List<CommunityComment>();

    public virtual ICollection<CommunityPost> CommunityPosts { get; set; } = new List<CommunityPost>();

    public virtual ICollection<ConversationParticipant> ConversationParticipants { get; set; } = new List<ConversationParticipant>();

    public virtual ICollection<Friendship> FriendshipAddressees { get; set; } = new List<Friendship>();

    public virtual ICollection<Friendship> FriendshipRequesters { get; set; } = new List<Friendship>();

    public virtual PartnerProfile? PartnerProfileAccount { get; set; }

    public virtual ICollection<PartnerProfile> PartnerProfileReviewedByNavigations { get; set; } = new List<PartnerProfile>();

    public virtual ICollection<PaymentShare> PaymentShares { get; set; } = new List<PaymentShare>();

    public virtual ICollection<PlanPurchase> PlanPurchases { get; set; } = new List<PlanPurchase>();

    public virtual Currency? PreferredCurrencyNavigation { get; set; }

    public virtual ICollection<TripPlanShare> TripPlanShares { get; set; } = new List<TripPlanShare>();

    public virtual ICollection<TripPlan> TripPlans { get; set; } = new List<TripPlan>();

    public virtual ICollection<CommunityPost> Posts { get; set; } = new List<CommunityPost>();
}
