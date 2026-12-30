using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetBadge
{
    public long AssetId { get; set; }

    public long UniverseId { get; set; }

    public bool Enabled { get; set; }
}
