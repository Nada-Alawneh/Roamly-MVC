namespace Roamly.Web.Data.Entities;

public sealed class BookingPayout
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid BeneficiaryId { get; set; }
    public long AmountMinor { get; set; }
    public string CurrencyCode { get; set; } = null!;
    public string Status { get; set; } = null!;
    public string TransferKey { get; set; } = null!;
    public string? ProviderReference { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? SettledUtc { get; set; }
}
