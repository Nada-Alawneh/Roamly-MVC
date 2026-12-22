using System.ComponentModel.DataAnnotations;

namespace Roamly.Web.Data.Entities;

public partial class CoordinationRequest
{
    [MaxLength(160)]
    public string? ActivityArabic { get; set; }

}
