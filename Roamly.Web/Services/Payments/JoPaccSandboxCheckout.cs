using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Agreements;

namespace Roamly.Web.Services.Payments;

public sealed class JoPaccSandboxCheckout(HttpClient http, RoamlyDbContext db, BookingAllocationService allocations)
{
    public const string SandboxOrigin = "https://jpcjofsdev.apigw-az-eu.webmethods.io";
    private const string Path = "/gateway/RFC%20-%20Payment%20Initiation%20Services%20%28PIS%29/v0.4.3/PIS/initiation";

    public async Task<string> Start(Guid id, Guid traveler, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = 'roamly-demo-payment', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
            IF @result < 0 THROW 51071, 'Checkout is busy.', 1;
            """, ct);
        var booking = await db.Bookings.AsNoTracking().SingleOrDefaultAsync(row => row.BookingId == id && row.TravelerId == traveler, ct);
        if (booking is null) return "Missing";
        var attempt = await db.JoPaccCheckoutAttempts.FindAsync([id], ct);
        if (attempt?.MessageId is not null) return "Submitted";
        if (booking.Status != "PendingPayment" || booking.PaymentExpiresUtc is null || booking.PaymentExpiresUtc <= DateTime.UtcNow ||
            booking.PaymentMode != "Full" || booking.CurrencyCode != "JOD") return "Closed";
        if (ServiceBookingSignatures.Required(booking) && !await ServiceBookingSignatures.BothSignedAsync(db, booking, ct))
            return "AwaitingSignatures";
        if (await allocations.Calculate(booking, ct) is null) return "AllocationUnavailable";
        if (attempt is null)
        {
            attempt = new JoPaccCheckoutAttempt { BookingId = id };
            db.Add(attempt);
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);

        var amount = new { amount = booking.GrossMinor / 1000m, currency = "JOD" };
        using var request = new HttpRequestMessage(HttpMethod.Post, Path);
        request.Headers.Add("x-interactions-id", Guid.NewGuid().ToString());
        request.Headers.Add("x-idempotency-key", id.ToString());
        request.Content = JsonContent.Create(new
        {
            groupHeader = new { batchBooking = "true", numberOfTrx = "1", paymentMethod = "DOMESTIC.CLIQ",
                totalTrxAmount = amount, batchPurpose = "PIS.IPS.Initiation.ecom" },
            instructionsInfo = new[] { new { trxAmount = amount, identifications = new { endToEnd = Reference(id) },
                remittanceInformation = new { unstructured = new[] { "Roamly sandbox reservation" } } } }
        });
        using var json = await ReadResponse(request, ct);
        if (json is null) return "GatewayUnavailable";
        var messageId = Read(json.RootElement, "messageId");
        if (messageId is not { Length: > 0 and <= 160 }) return "GatewayUnavailable";
        attempt.MessageId = messageId;
        attempt.GatewayStatus = SafeStatus(json.RootElement);
        await db.SaveChangesAsync(ct);
        return "Submitted";
    }

    public async Task<string> Refresh(Guid id, Guid traveler, CancellationToken ct)
    {
        var attempt = await db.JoPaccCheckoutAttempts.Include(row => row.Booking)
            .SingleOrDefaultAsync(row => row.BookingId == id && row.Booking.TravelerId == traveler, ct);
        if (attempt?.MessageId is not { } messageId) return "Missing";
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Path}/{Uri.EscapeDataString(messageId)}");
        request.Headers.Add("x-interactions-id", Guid.NewGuid().ToString());
        using var json = await ReadResponse(request, ct);
        if (json is null) return "GatewayUnavailable";
        var root = json.RootElement;
        if (Read(root, "messageId") != messageId || !Matches(root, attempt.Booking)) return "Mismatch";
        attempt.GatewayStatus = SafeStatus(root);
        await db.SaveChangesAsync(ct);
        return "Submitted";
    }

    private async Task<JsonDocument?> ReadResponse(HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return null;
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            return await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        }
        catch (Exception error) when (error is HttpRequestException or JsonException ||
                                      error is OperationCanceledException && !ct.IsCancellationRequested)
        {
            return null;
        }
    }

    private static bool Matches(JsonElement root, Booking booking)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("instructionsInfo", out var instructions) || instructions.ValueKind != JsonValueKind.Array ||
            instructions.GetArrayLength() != 1) return false;
        var item = instructions[0];
        if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("identifications", out var ids) || Read(ids, "endToEnd") != Reference(booking.BookingId) ||
            !item.TryGetProperty("trxAmount", out var amount) || Read(amount, "currency") != booking.CurrencyCode ||
            !amount.TryGetProperty("amount", out var number)) return false;
        var text = number.ValueKind == JsonValueKind.String ? number.GetString() : number.GetRawText();
        return decimal.TryParse(text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var value) &&
            value * 1000 == booking.GrossMinor;
    }

    private static string Reference(Guid id) => $"ROAMLY-{id:N}";
    private static string? Read(JsonElement obj, string name) => obj.ValueKind == JsonValueKind.Object &&
        obj.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    private static string SafeStatus(JsonElement root) => Read(root, "totalResult") switch
    {
        "Accepted" => "Accepted",
        "Rejected" => "Rejected",
        "Pending" => "Pending",
        _ => "Unknown"
    };
}
