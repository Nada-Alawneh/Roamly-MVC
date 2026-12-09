using System;
using System.Collections.Generic;

namespace Roamly.Web.Data.Entities;

public partial class CommunityComment
{
    public long CommentId { get; set; }

    public Guid PostId { get; set; }

    public Guid AuthorId { get; set; }

    public string Body { get; set; } = null!;

    public DateTime CreatedUtc { get; set; }

    public virtual Account Author { get; set; } = null!;

    public virtual CommunityPost Post { get; set; } = null!;
}
