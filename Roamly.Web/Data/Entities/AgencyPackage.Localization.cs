using System.ComponentModel.DataAnnotations;

namespace Roamly.Web.Data.Entities;

public partial class AgencyPackage
{
    [MaxLength(160)]
    public string? TitleArabic { get; set; }

    [MaxLength(2000)]
    public string? DescriptionArabic { get; set; }

    [MaxLength(200)]
    public string? PickupArabic { get; set; }

    [MaxLength(200)]
    public string? DropoffArabic { get; set; }

}
