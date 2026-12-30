using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationAdminMessage
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long ActorId { get; set; }

    public string Subject { get; set; } = null!;

    public string Body { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
}
