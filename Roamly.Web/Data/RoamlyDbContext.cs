using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data;

public sealed class RoamlyDbContext : IdentityDbContext<RoamlyIdentityUser, IdentityRole<Guid>, Guid>
{
    public RoamlyDbContext(DbContextOptions<RoamlyDbContext> options)
        : base(options)
    {
    }

    public DbSet<Account> Accounts { get; set; }

    public DbSet<AgencyPackage> AgencyPackages { get; set; }

    public DbSet<Booking> Bookings { get; set; }

    public DbSet<Category> Categories { get; set; }

    public DbSet<CommunityComment> CommunityComments { get; set; }

    public DbSet<CommunityMedium> CommunityMedia { get; set; }

    public DbSet<CommunityPost> CommunityPosts { get; set; }

    public DbSet<Conversation> Conversations { get; set; }

    public DbSet<ConversationParticipant> ConversationParticipants { get; set; }

    public DbSet<CoordinationRequest> CoordinationRequests { get; set; }

    public DbSet<Currency> Currencies { get; set; }

    public DbSet<CustomPackageOffer> CustomPackageOffers { get; set; }

    public DbSet<Employee> Employees { get; set; }

    public DbSet<EmployeeBranch> EmployeeBranches { get; set; }

    public DbSet<Friendship> Friendships { get; set; }

    public DbSet<Message> Messages { get; set; }

    public DbSet<OfferMedium> OfferMedia { get; set; }

    public DbSet<PackageDay> PackageDays { get; set; }

    public DbSet<PackageStop> PackageStops { get; set; }

    public DbSet<PartnerProfile> PartnerProfiles { get; set; }

    public DbSet<PaymentShare> PaymentShares { get; set; }

    public DbSet<Place> Places { get; set; }

    public DbSet<Plan> Plans { get; set; }

    public DbSet<PlanPurchase> PlanPurchases { get; set; }

    public DbSet<ServiceBranch> ServiceBranches { get; set; }

    public DbSet<ServiceEmployee> ServiceEmployees { get; set; }

    public DbSet<SupplierService> SupplierServices { get; set; }

    public DbSet<TripPlan> TripPlans { get; set; }

    public DbSet<TripPlanDay> TripPlanDays { get; set; }

    public DbSet<TripPlanShare> TripPlanShares { get; set; }

    public DbSet<TripPlanStop> TripPlanStops { get; set; }

    public DbSet<AccountReview> AccountReviews => Set<AccountReview>();
    public DbSet<LocalHostProfile> LocalHostProfiles => Set<LocalHostProfile>();
    public DbSet<HostingRequest> HostingRequests => Set<HostingRequest>();
    public DbSet<BookingRevision> BookingRevisions => Set<BookingRevision>();
    public DbSet<TravelerContinuation> TravelerContinuations => Set<TravelerContinuation>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<JoPaccCheckoutAttempt> JoPaccCheckoutAttempts => Set<JoPaccCheckoutAttempt>();
    public DbSet<AgreementSignature> AgreementSignatures => Set<AgreementSignature>();
    public DbSet<BookingRefund> BookingRefunds => Set<BookingRefund>();
    public DbSet<BookingPayout> BookingPayouts => Set<BookingPayout>();
    public DbSet<AssistantChat> AssistantChats => Set<AssistantChat>();
    public DbSet<AssistantMessage> AssistantMessages => Set<AssistantMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<RoamlyIdentityUser>().HasOne<Account>().WithOne()
            .HasForeignKey<RoamlyIdentityUser>(user => user.AccountId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RoamlyDbContext).Assembly);
    }
}

