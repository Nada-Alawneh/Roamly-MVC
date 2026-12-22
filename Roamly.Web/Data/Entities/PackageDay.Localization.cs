using System.ComponentModel.DataAnnotations;

namespace Roamly.Web.Data.Entities;

public partial class PackageDay
{
    [MaxLength(160)]
    public string? TitleArabic { get; set; }

    [MaxLength(2000)]
    public string? DetailsArabic { get; set; }

    [MaxLength(500)]
    public string? TransportArabic { get; set; }

    [MaxLength(250)]
    public string? MealsArabic { get; set; }

}
