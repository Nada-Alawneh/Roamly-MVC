namespace Roamly.Web.Data.Entities;

public partial class PartnerProfile
{
    public DateTime? ManualAccessUntilUtc { get; set; }
    public Guid? ManualAccessGrantedById { get; set; }
}
