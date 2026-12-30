using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetIcon
{
    public long Id { get; set; }

    public long AssetId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string ContentUrl { get; set; } = null!;

    public short ModerationStatus { get; set; }
}
