using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationUpdateProduct
{
    public long Id { get; set; }

    public long ActorId { get; set; }

    public long AssetId { get; set; }

    public bool IsLimited { get; set; }

    public bool IsLimitedUnique { get; set; }

    public bool IsForSale { get; set; }

    public int? PriceInRobux { get; set; }

    public int? PriceInTickets { get; set; }

    public int? MaxCopies { get; set; }

    public DateTime? OffsaleAt { get; set; }

    public DateTime CreatedAt { get; set; }
}
