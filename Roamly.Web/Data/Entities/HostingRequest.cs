namespace Roamly.Web.Data.Entities;

public sealed class HostingRequest
{
    public Guid Id { get; set; }
    public Guid SupplierId { get; set; }
    public Guid HostId { get; set; }
    public Guid? ServiceId { get; set; }
    public DateTime StartsUtc { get; set; }
    public short PartySize { get; set; }
    /// <summary>Where she cooks: one of her areas, chosen with the request. Empty for requests made before it was asked.</summary>
    public int? PlaceId { get; set; }
    public string Dish { get; set; } = null!;
    public string? DietaryNotes { get; set; }
    public string? PrivateMeetingDetails { get; set; }
    public long FeeMinor { get; set; }
    public string CurrencyCode { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTime? DecisionUtc { get; set; }
    public string? DecisionReason { get; set; }
    public byte[] Version { get; set; } = null!;

    /// <summary>When the record was added, so lists show the newest first. Empty for records made before it was kept.</summary>
    public DateTime? CreatedUtc { get; set; }
}
