using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationUnban
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long ActorId { get; set; }

    public DateTime CreatedAt { get; set; }
}
