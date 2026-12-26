using System.Globalization;
using System.Text.RegularExpressions;

namespace Roamly.Web.Services.Display;

/// <summary>One way to write an amount: 16 JOD, 16.50 JOD. Three zeros after the point read like thousands, so they are never shown.</summary>
public static partial class Price
{
    public static string Amount(decimal value) => value.ToString(value == decimal.Truncate(value) ? "0" : "0.00#", CultureInfo.InvariantCulture);

    public static string Text(long minor, int digits, string? currency) => Amount(minor / (decimal)Math.Pow(10, digits)) + " " + currency;

    /// <summary>The same rule for terms that were saved and signed as text: only the display changes.</summary>
    public static string Tidy(string text) => ZeroFraction().Replace(text, "$1");

    [GeneratedRegex(@"(\d)\.000(?=\s)")]
    private static partial Regex ZeroFraction();
}
