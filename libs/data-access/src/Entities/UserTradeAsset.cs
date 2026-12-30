using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserTradeAsset
{
    public long TradeId { get; set; }

    public long UserAssetId { get; set; }

    public long UserId { get; set; }
}
