using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Agreements;

/// <summary>Every paid booking is signed by the traveler and by the supplier or travel agency before payment.</summary>
public static class BookingSignatures
{
    /// <summary>Both sides have 24 hours to sign and pay, and never past eight in the morning of the visit day.</summary>
    public static DateTime Deadline(DateTime now, DateOnly visit)
    {
        var morning = TimeZoneInfo.ConvertTimeToUtc(visit.ToDateTime(new TimeOnly(8, 0)), Roamly.Web.Services.Hosting.HostingService.JordanTime);
        return morning < now.AddHours(24) ? morning : now.AddHours(24);
    }

    public static bool Required(Booking booking) => booking.PaymentMode != "None";

    public static string PartnerPage(Booking booking) =>
        booking.ServiceId != null ? "/supplier/bookings" : "/agency/bookings";

    public static bool IsOpen(Booking booking, DateTime now) =>
        Required(booking) && booking.Status == "PendingPayment" && booking.PaymentExpiresUtc > now;

    public static async Task<bool> BothSignedAsync(RoamlyDbContext db, Booking booking, CancellationToken ct) =>
        await db.AgreementSignatures.CountAsync(row => row.AgreementKind == "booking" && row.AgreementId == booking.BookingId &&
            (row.SignerId == booking.TravelerId || row.SignerId == booking.PartnerId), ct) == 2;

    public static void Notify(RoamlyDbContext db, Guid recipient, Guid booking, string stage, string title, string link)
    {
        db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(), AccountId = recipient, EventKey = $"service-agreement:{booking:N}:{stage}",
            Channel = "InApp", Status = "Pending", CreatedUtc = DateTime.UtcNow,
            PayloadJson = JsonSerializer.Serialize(new { title, link })
        });
        // The traveler has a limited time to pay, so this step also goes out by email (see WorkflowEmail).
        if (stage == "ready")
            db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(), AccountId = recipient, EventKey = $"service-agreement:{booking:N}:{stage}",
                Channel = "Email", Status = "Pending", CreatedUtc = DateTime.UtcNow, NextAttemptUtc = DateTime.UtcNow, PayloadJson = "{}"
            });
    }
}
