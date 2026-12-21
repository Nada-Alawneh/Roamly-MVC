namespace Roamly.Web.Data.Entities;

public sealed class BookingRevision
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid ProposedById { get; set; }
    public string TermsJson { get; set; } = null!;
    public string Reason { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTime CreatedUtc { get; set; }
    public DateTime? DecidedUtc { get; set; }
    public byte[] Version { get; set; } = null!;
}
