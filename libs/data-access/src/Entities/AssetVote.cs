using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetVote
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long AssetId { get; set; }

    public int Type { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
