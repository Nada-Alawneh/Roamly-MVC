using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Roamly.Web.Data.Entities;

[Table("JoPaccCheckoutAttempts", Schema = "roamly")]
public sealed class JoPaccCheckoutAttempt
{
    [Key, ForeignKey(nameof(Booking))]
    public Guid BookingId { get; set; }

    [StringLength(160)]
    public string? MessageId { get; set; }

    [StringLength(80)]
    public string? GatewayStatus { get; set; }

    public Booking Booking { get; set; } = null!;
}
