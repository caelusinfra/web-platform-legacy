using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserBan
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long AuthorUserId { get; set; }

    public string Reason { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? ExpiredAt { get; set; }

    public string? InternalReason { get; set; }
}
