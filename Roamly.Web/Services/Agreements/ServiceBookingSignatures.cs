using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Services.Agreements;

public static class ServiceBookingSignatures
{
    public static bool Required(Booking booking) => booking.ServiceId != null && booking.PaymentMode != "None";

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
    }
}
