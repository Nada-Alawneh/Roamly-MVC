using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class ConversationParticipant
{
    public Guid ConversationId { get; set; }

    public Guid AccountId { get; set; }

    public DateTime? HiddenUtc { get; set; }

    public DateTime? LastReadUtc { get; set; }

    public virtual Account Account { get; set; } = null!;

    public virtual Conversation Conversation { get; set; } = null!;

    public virtual ICollection<CustomPackageOffer> CustomPackageOffers { get; set; } = new List<CustomPackageOffer>();

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();
}
