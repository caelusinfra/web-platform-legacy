using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationGiveRobux
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long AuthorUserId { get; set; }

    public long Amount { get; set; }

    public DateTime CreatedAt { get; set; }
}
