using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationBan
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long ActorId { get; set; }

    public string Reason { get; set; } = null!;

    public string? InternalReason { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ExpiredAt { get; set; }
}
