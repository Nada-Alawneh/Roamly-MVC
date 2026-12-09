using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class CommunityPost
{
    public Guid PostId { get; set; }

    public Guid AuthorId { get; set; }

    public int? PlaceId { get; set; }

    public Guid? PartnerId { get; set; }

    public Guid? BookingId { get; set; }

    public string Kind { get; set; } = null!;

    public string Body { get; set; } = null!;

    public byte? Rating { get; set; }

    public DateTime CreatedUtc { get; set; }

    public virtual Account Author { get; set; } = null!;

    public virtual Booking? Booking { get; set; }

    public virtual ICollection<CommunityComment> CommunityComments { get; set; } = new List<CommunityComment>();

    public virtual ICollection<CommunityMedium> CommunityMedia { get; set; } = new List<CommunityMedium>();

    public virtual PartnerProfile? Partner { get; set; }

    public virtual Place? Place { get; set; }

    public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();
}
