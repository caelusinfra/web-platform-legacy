using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class GroupSocialLink
{
    public long Id { get; set; }

    public long GroupId { get; set; }

    public int Type { get; set; }

    public string Url { get; set; } = null!;

    public string Title { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
