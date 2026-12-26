using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Roamly.Web.Services.Navigation;

/// <summary>One back link at the top of every signed-in page. It always names the page it opens, one level up.</summary>
public static class BackLinks
{
    private const string Key = "BackLink";

    /// <summary>For pages whose parent depends on the record they show.</summary>
    public static void SetBack(this ViewDataDictionary view, string href, string label) => view[Key] = (href, label);

    public static (string Href, string Label)? For(ViewDataDictionary view, string path, ClaimsPrincipal user)
    {
        if (view[Key] is ValueTuple<string, string> chosen) return chosen;
        path = path.TrimEnd('/').ToLowerInvariant();
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var record = parts.Length > 1 && Guid.TryParse(parts[^1], out _);

        if (record)
        {
            (string, string)? parent = parts switch
            {
                ["inbox", "service", _] => ("/jordan/offers?kind=services", "Back to services"),
                ["inbox", _] => ("/inbox", "Back to messages"),
                ["billing", ..] => ("/billing", "Back to billing"),
                ["agency", _] => ("/agency/packages", "Back to packages"),
                ["hosting", "hosts", _] => ("/hosting/hosts", "Back to local hosts"),
                ["supplier", "dish", _] => ("/supplier#new-service", "Back to services"),
                ["hosting", _] => ("/hosting", user.IsInRole("Host") ? "Back to my requests" : "Back to hosting requests"),
                ["package-changes", "start", _] => ("/jordan/offers?kind=packages", "Back to packages"),
                ["package-changes", _] => ("/package-changes", "Back to package change requests"),
                ["admin", "account-reviews", _] => ("/admin/account-reviews", "Back to all accounts"),
                ["jordan", "my-trips", _] => ("/jordan/my-trips", "Back to My Trips"),
                _ => null
            };
            if (parent is not null) return parent;
        }
        if (path == "/supplier/service-assistant") return ("/supplier", "Back to services");
        if (user.IsInRole("Traveler"))
            return path switch
            {
                "/jordan/my-trips" => ("/", "Back to home"),
                "/jordan/plan/result" or "/jordan/plan" => ("/jordan/journey", "Back to planning choices"),
                "/billing" or "/inbox" or "/inbox/notifications" or "/account/preferences" or "/package-changes" or "/flow-chart" => ("/jordan/my-trips", "Back to My Trips"),
                _ => null
            };
        var home = user.IsInRole("Admin") ? "/admin/overview" : user.IsInRole("Supplier") ? "/supplier/overview"
            : user.IsInRole("Agency") ? "/agency" : user.IsInRole("Host") ? "/hosting/overview" : null;
        // The public pages keep the main menu as their way around.
        return home is null || path == home || path.Length == 0 || parts[0] is "jordan" or "community" or "about" or "contact" or "status"
            ? null : (home, "Back to my dashboard");
    }
}
