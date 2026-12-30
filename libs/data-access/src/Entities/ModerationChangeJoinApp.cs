using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationChangeJoinApp
{
    public long Id { get; set; }

    public string ApplicationId { get; set; } = null!;

    public long AuthorUserId { get; set; }

    public int NewStatus { get; set; }

    public DateTime CreatedAt { get; set; }
}
