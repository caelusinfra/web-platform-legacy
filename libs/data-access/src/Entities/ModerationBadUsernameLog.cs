using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationBadUsernameLog
{
    public long Id { get; set; }

    public string Username { get; set; } = null!;

    public long UserId { get; set; }

    public long AuthorId { get; set; }

    public DateTime CreatedAt { get; set; }
}
