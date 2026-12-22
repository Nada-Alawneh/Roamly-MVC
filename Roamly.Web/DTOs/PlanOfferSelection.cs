using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;

namespace Roamly.Web.DTOs;

public sealed record PlanOfferSelection(string Kind, Guid Id, DateOnly? Date, short Travelers, decimal Total, string Currency, string ReturnTo)
{
    public string BookingPath => QueryHelpers.AddQueryString($"/jordan/reserve/{Kind}/{Id}",
        new Dictionary<string, string?>
        {
            ["date"] = Date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["party"] = Travelers.ToString(CultureInfo.InvariantCulture),
            ["returnTo"] = ReturnTo
        });
}
