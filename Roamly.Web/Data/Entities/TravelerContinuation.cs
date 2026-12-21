namespace Roamly.Web.Data.Entities;

public sealed class TravelerContinuation
{
    public Guid Id { get; set; }
    public Guid? TravelerId { get; set; }
    public string Action { get; set; } = null!;
    public string PayloadJson { get; set; } = null!;
    public DateTime CreatedUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
    public DateTime? ConsumedUtc { get; set; }
}
