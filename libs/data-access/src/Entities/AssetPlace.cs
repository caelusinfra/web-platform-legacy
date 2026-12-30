using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetPlace
{
    public long AssetId { get; set; }

    public int MaxPlayerCount { get; set; }

    public int ServerFillMode { get; set; }

    public int? ServerSlotSize { get; set; }

    public bool IsVipEnabled { get; set; }

    public int? VipPrice { get; set; }

    public bool IsPublicDomain { get; set; }

    public int Access { get; set; }

    public long VisitCount { get; set; }
}
