using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetGamepass
{
    public long AssetId { get; set; }

    public long UniverseId { get; set; }

    public int PriceRobux { get; set; }

    public bool IsForSale { get; set; }

    public int Sales { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Asset Asset { get; set; } = null!;

    public virtual Universe Universe { get; set; } = null!;
}
