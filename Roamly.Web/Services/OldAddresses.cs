namespace Roamly.Web.Services;

// Addresses the site used before, such as /travelerDashboard/index.html, and pages that joined another page.
// Saved links, emails and notifications may still hold them, so each one opens its page today.
public static class OldAddresses
{
    private static readonly Dictionary<string, string> Pages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/index.html"] = "/",
        ["/travelerDashboard"] = "/",
        ["/travelerDashboard/index.html"] = "/",
        ["/travelerDashboard/about.html"] = "/about",
        ["/travelerDashboard/booking-guide.html"] = "/jordan/journey",
        ["/booking-guide"] = "/jordan/journey",
        ["/earnings"] = "/billing",
        ["/travelerDashboard/community.html"] = "/community",
        ["/travelerDashboard/Contact-Us.html"] = "/contact",
        ["/travelerDashboard/jordan-narrative.html"] = "/jordan/narrative",
        ["/travelerDashboard/destinations.html"] = "/jordan/narrative",
        ["/travelerDashboard/pricing.html"] = "/pricing",
        ["/travelerDashboard/payment.html"] = "/pricing",
        ["/travelerDashboard/privacy-policy.html"] = "/privacy",
        ["/travelerDashboard/terms.html"] = "/terms",
        ["/travelerDashboard/sign-in.html"] = "/sign-in",
        ["/travelerDashboard/set-password.html"] = "/sign-in",
        ["/travelerDashboard/ai-planner.html"] = "/jordan/plan",
        ["/travelerDashboard/deals.html"] = "/jordan/journey",
        ["/travelerDashboard/adventure-marketplace.html"] = "/jordan/offers",
        ["/travelerDashboard/itineraries.html"] = "/jordan/my-trips",
        ["/travelerDashboard/trip.html"] = "/jordan/my-trips",
        ["/travelerDashboard/profile.html"] = "/account/preferences",
        ["/travelerDashboard/settings.html"] = "/account/preferences",
        ["/travelerDashboard/partner-onboarding.html"] = "/subscriptions",
        ["/hostDashboard/index.html"] = "/hosting/overview",
        ["/supplierDashboard/index.html"] = "/supplier/overview",
        ["/supplierDashboard/supplier-dashboard.html"] = "/supplier/overview",
        ["/supplierDashboard/profile.html"] = "/supplier/profile",
        ["/agencyDashboard/index.html"] = "/agency",
        ["/agencyDashboard/coordination.html"] = "/agency",
        ["/agencyDashboard/packages.html"] = "/jordan/packages",
        ["/adminDashboard/admin.html"] = "/admin/overview",
        ["/adminDashboard/profile.html"] = "/admin/account-reviews"
    };

    // Longer sections come first.
    private static readonly (string Old, string Now)[] Sections =
    [
        ("/supplierDashboard/catalog", "/supplier"), ("/supplierDashboard", "/supplier"),
        ("/agencyDashboard/package-studio", "/agency"), ("/agencyDashboard", "/agency"), ("/adminDashboard", "/admin")
    ];

    public static string? Current(PathString path)
    {
        if (Pages.TryGetValue(path.Value ?? "", out var page)) return page;
        foreach (var (old, now) in Sections)
            if (path.StartsWithSegments(old, out var rest)) return now + rest.ToUriComponent();
        return null;
    }

    public static IApplicationBuilder UseOldAddresses(this IApplicationBuilder app) => app.Use((context, next) =>
    {
        if (Current(context.Request.Path) is not { } address) return next(context);
        // A form sent from a page that was already open keeps its method and its fields.
        context.Response.Redirect(context.Request.PathBase + address + context.Request.QueryString, permanent: false, preserveMethod: true);
        return Task.CompletedTask;
    });
}
