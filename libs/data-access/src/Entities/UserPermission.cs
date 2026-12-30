using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserPermission
{
    public long UserId { get; set; }

    public int Permission { get; set; }

    public DateTime CreatedAt { get; set; }
}
