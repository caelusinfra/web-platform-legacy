using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserMessage
{
    public long Id { get; set; }

    public long UserIdFrom { get; set; }

    public long UserIdTo { get; set; }

    public bool? IsRead { get; set; }

    public string Subject { get; set; } = null!;

    public string Body { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public bool IsArchived { get; set; }
}
