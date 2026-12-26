using System.Text.Json;
using System.Text.RegularExpressions;

namespace Roamly.Web.Services.Display;

/// <summary>
/// The currency a visitor reads prices in. Roamly sells and is paid in Jordanian dinars; another currency is worked out from the day's
/// exchange rate for reading only. The choice is a cookie, and nothing about the visitor is sent when the rates are fetched.
/// </summary>
public sealed partial class ExchangeRates(HttpClient client, IWebHostEnvironment site, ILogger<ExchangeRates> log)
{
    public const string Cookie = "roamly.currency";
    public const string Home = "JOD";
    /// <summary>How many units of Code one dinar buys. Rate is null when the rates could not be read, and prices then stay in dinars.</summary>
    public sealed record Choice(string Code, decimal? Rate, decimal? DollarRate);

    private static readonly string[] Sources =
    [
        "https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/jod.json",
        "https://latest.currency-api.pages.dev/v1/currencies/jod.json"
    ];
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static Dictionary<string, decimal>? rates;
    private static DateTime nextReadUtc;

    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex Code();

    public async Task<Choice> ForAsync(HttpContext context)
    {
        var code = context.Request.Cookies[Cookie];
        // Dinars need the dollar's rate too: older fees are in dollars and are read in dinars.
        if (code is null || code == Home || !Code().IsMatch(code))
            return new(Home, 1, (await ReadAsync(context.RequestAborted))?.GetValueOrDefault("usd"));
        var today = await ReadAsync(context.RequestAborted);
        return today is null ? new(code, null, null)
            : new(code, today.TryGetValue(code.ToLowerInvariant(), out var rate) ? rate : null, today.GetValueOrDefault("usd"));
    }

    private async Task<Dictionary<string, decimal>?> ReadAsync(CancellationToken ct)
    {
        if (DateTime.UtcNow < nextReadUtc) return rates;
        await Gate.WaitAsync(ct);
        try
        {
            if (DateTime.UtcNow < nextReadUtc) return rates;
            var saved = Path.Combine(site.ContentRootPath, "App_Data", "exchange-rates.json");
            foreach (var source in Sources)
            {
                try
                {
                    var json = await client.GetStringAsync(source, ct);
                    rates = Parse(json);
                    nextReadUtc = DateTime.UtcNow.AddHours(12);
                    Directory.CreateDirectory(Path.GetDirectoryName(saved)!);
                    await File.WriteAllTextAsync(saved, json, ct);
                    return rates;
                }
                catch (Exception error) when (error is HttpRequestException or JsonException or KeyNotFoundException or IOException or UnauthorizedAccessException
                    || error is TaskCanceledException && !ct.IsCancellationRequested)
                {
                    log.LogWarning("Exchange rates could not be read or saved ({Reason}).", error.GetType().Name);
                    if (rates is not null && DateTime.UtcNow < nextReadUtc) return rates;
                }
            }
            // The last rates that were read are still close, so they serve until the source answers again.
            nextReadUtc = DateTime.UtcNow.AddMinutes(10);
            try { if (rates is null && File.Exists(saved)) rates = Parse(await File.ReadAllTextAsync(saved, ct)); }
            catch (Exception error) when (error is IOException or JsonException or KeyNotFoundException) { }
            return rates;
        }
        finally { Gate.Release(); }
    }

    private static Dictionary<string, decimal> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var result = new Dictionary<string, decimal>();
        foreach (var row in document.RootElement.GetProperty("jod").EnumerateObject())
            if (row.Name.Length == 3 && row.Value.TryGetDecimal(out var rate) && rate > 0) result[row.Name] = rate;
        return result.Count > 100 ? result : throw new JsonException("Too few rates.");
    }
}
