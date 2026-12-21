using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class Conversation
{
    public Guid ConversationId { get; set; }

    public string ConversationKind { get; set; } = null!;

    public Guid? ServiceId { get; set; }

    public Guid? PackageId { get; set; }

    public Guid? RequestId { get; set; }

    public Guid? HostingRequestId { get; set; }

    public Guid? AccountReviewId { get; set; }

    public DateTime StartedUtc { get; set; }

    public virtual ICollection<ConversationParticipant> ConversationParticipants { get; set; } = new List<ConversationParticipant>();

    public virtual ICollection<CustomPackageOffer> CustomPackageOffers { get; set; } = new List<CustomPackageOffer>();

    public virtual AgencyPackage? Package { get; set; }

    public virtual CoordinationRequest? Request { get; set; }

    public virtual SupplierService? Service { get; set; }
}
