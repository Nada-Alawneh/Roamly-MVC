namespace Roamly.Web.Data.Entities;

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public string EventKey { get; set; } = null!;
    public string Channel { get; set; } = null!;
    public string PayloadJson { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTime CreatedUtc { get; set; }
    public DateTime? ReadUtc { get; set; }
    public DateTime? SentUtc { get; set; }
    public DateTime? NextAttemptUtc { get; set; }
}
