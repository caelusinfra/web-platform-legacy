using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class GroupWall
{
    public long Id { get; set; }

    public long GroupId { get; set; }

    public long UserId { get; set; }

    public string Content { get; set; } = null!;

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
