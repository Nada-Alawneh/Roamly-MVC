using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class Message
{
    public long MessageId { get; set; }

    public Guid ConversationId { get; set; }

    public Guid SenderId { get; set; }

    public string Body { get; set; } = null!;

    public DateTime SentUtc { get; set; }

    public virtual ConversationParticipant ConversationParticipant { get; set; } = null!;
}
