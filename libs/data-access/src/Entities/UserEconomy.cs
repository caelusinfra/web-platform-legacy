using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserEconomy
{
    public long UserId { get; set; }

    public int BalanceRobux { get; set; }
}
