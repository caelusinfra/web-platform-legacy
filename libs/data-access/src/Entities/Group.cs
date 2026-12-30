using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class Group
{
    public long Id { get; set; }

    public long? UserId { get; set; }

    public bool Locked { get; set; }

    public string Name { get; set; } = null!;

    public string Description { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public long? EmblemId { get; set; }
}
