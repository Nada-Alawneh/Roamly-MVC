namespace Roamly.Web.Data.Entities;

public sealed class AccountReview
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public Guid? ReviewerId { get; set; }
    public string Status { get; set; } = null!;
    [System.ComponentModel.DataAnnotations.MaxLength(500)]
    public string? ApplicationDetails { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? DecidedUtc { get; set; }
}
