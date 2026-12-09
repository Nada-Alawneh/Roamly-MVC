using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class Friendship
{
    public Guid RequesterId { get; set; }

    public Guid AddresseeId { get; set; }

    public string Status { get; set; } = null!;

    public Guid PairLow { get; set; }

    public Guid PairHigh { get; set; }

    public virtual Account Addressee { get; set; } = null!;

    public virtual Account Requester { get; set; } = null!;
}
