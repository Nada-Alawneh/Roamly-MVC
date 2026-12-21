namespace Roamly.Web.Data.Entities;

public sealed class HostingRequest
{
    public Guid Id { get; set; }
    public Guid SupplierId { get; set; }
    public Guid HostId { get; set; }
    public Guid? ServiceId { get; set; }
    public DateTime StartsUtc { get; set; }
    public short PartySize { get; set; }
    public string Dish { get; set; } = null!;
    public string? DietaryNotes { get; set; }
    public string? PrivateMeetingDetails { get; set; }
    public long FeeMinor { get; set; }
    public string CurrencyCode { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTime? DecisionUtc { get; set; }
    public string? DecisionReason { get; set; }
    public byte[] Version { get; set; } = null!;
}
