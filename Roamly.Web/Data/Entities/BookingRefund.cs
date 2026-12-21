using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Roamly.Web.Data.Entities;

[Table("BookingRefunds", Schema = "roamly")]
[Index(nameof(BookingId), IsUnique = true)]
[Index(nameof(Reference), IsUnique = true)]
public sealed class BookingRefund
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public Guid RequestedById { get; set; }
    public Guid? ReviewedById { get; set; }
    [MaxLength(500)] public string Reason { get; set; } = null!;
    [MaxLength(500)] public string? ReviewNote { get; set; }
    [MaxLength(20)] public string Status { get; set; } = null!;
    [MaxLength(100)] public string? Reference { get; set; }
    public long AmountMinor { get; set; }
    public DateTime RequestedUtc { get; set; }
    public DateTime? ReviewedUtc { get; set; }
}
