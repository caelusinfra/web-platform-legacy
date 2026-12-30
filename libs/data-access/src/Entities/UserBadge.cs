using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserBadge
{
    public long UserId { get; set; }

    public long BadgeId { get; set; }

    public DateTime CreatedAt { get; set; }
}
