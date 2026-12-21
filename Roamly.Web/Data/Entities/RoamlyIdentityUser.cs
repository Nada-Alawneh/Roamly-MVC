using Microsoft.AspNetCore.Identity;

namespace Roamly.Web.Data.Entities;

public sealed class RoamlyIdentityUser : IdentityUser<Guid>
{
    public bool MustChangePassword { get; set; }
    public Guid AccountId { get; set; }
}
