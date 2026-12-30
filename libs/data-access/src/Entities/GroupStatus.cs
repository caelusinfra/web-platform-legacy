using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class GroupStatus
{
    public long Id { get; set; }

    public long GroupId { get; set; }

    public long UserId { get; set; }

    public string? Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
