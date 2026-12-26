namespace Roamly.Web.Data.Entities;

/// <summary>A travel agency asks a supplier whether they can provide something, before it belongs to any package.</summary>
public class SupplierInquiry
{
    public Guid Id { get; set; }
    public Guid AgencyId { get; set; }
    public Guid SupplierId { get; set; }
    /// <summary>The listed service the agency picked, when it asked about one.</summary>
    public Guid? ServiceId { get; set; }
    public int PlaceId { get; set; }
    public string Activity { get; set; } = null!;
    public string? ActivityArabic { get; set; }
    public string? Details { get; set; }
    public DateTime LocalTime { get; set; }
    public short GroupSize { get; set; }
    public bool PerPerson { get; set; }
    /// <summary>Pending, Quoted, Declined, Cancelled or Added.</summary>
    public string Status { get; set; } = null!;
    public long? QuotedMinor { get; set; }
    public DateTime? QuoteExpiresUtc { get; set; }
    /// <summary>The supplier's note with the price, or the reason for declining.</summary>
    public string? Answer { get; set; }
    /// <summary>The package activity it became.</summary>
    public Guid? RequestId { get; set; }
    public DateTime CreatedUtc { get; set; }
}
