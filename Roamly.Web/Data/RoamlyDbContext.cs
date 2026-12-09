using System;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Data;

public sealed class RoamlyDbContext : DbContext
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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RoamlyDbContext).Assembly);
    }
}

