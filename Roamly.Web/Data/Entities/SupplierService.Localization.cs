using System.ComponentModel.DataAnnotations;

namespace Roamly.Web.Data.Entities;

public partial class SupplierService
{
    [MaxLength(160)]
    public string? TitleArabic { get; set; }

    [MaxLength(2000)]
    public string? DescriptionArabic { get; set; }

    [MaxLength(500)]
    public string? AvailabilityArabic { get; set; }

}
