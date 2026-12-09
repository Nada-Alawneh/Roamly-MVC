using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class CommunityMedium
{
    public long MediaId { get; set; }

    public Guid PostId { get; set; }

    public string MediaKind { get; set; } = null!;

    public string StorageKey { get; set; } = null!;

    public virtual CommunityPost Post { get; set; } = null!;
}
