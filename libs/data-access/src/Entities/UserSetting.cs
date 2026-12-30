using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserSetting
{
    public long UserId { get; set; }

    public int InventoryPrivacy { get; set; }

    public int Theme { get; set; }

    public int Gender { get; set; }

    public int TradePrivacy { get; set; }

    public int TradeFilter { get; set; }

    public int PrivateMessagePrivacy { get; set; }
}
