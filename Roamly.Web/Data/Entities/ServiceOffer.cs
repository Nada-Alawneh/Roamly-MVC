namespace Roamly.Web.Data.Entities;

/// <summary>A price the supplier sends one traveler inside their chat about a service: its own date, group and total.</summary>
public class ServiceOffer
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid TravelerId { get; set; }
    public short PartySize { get; set; }
    public DateOnly ServiceDate { get; set; }
    public long TotalMinor { get; set; }
    public string Note { get; set; } = null!;
    /// <summary>A newer offer in the same chat withdraws the one before it.</summary>
    public bool Withdrawn { get; set; }
    public DateTime ExpiresUtc { get; set; }
    public DateTime CreatedUtc { get; set; }
    public Guid? BookingId { get; set; }
}
