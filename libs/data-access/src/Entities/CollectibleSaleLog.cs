using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class CollectibleSaleLog
{
    public long Id { get; set; }

    public long AssetId { get; set; }

    public long Amount { get; set; }

    public DateTime CreatedAt { get; set; }
}
