using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetComment
{
    public long Id { get; set; }

    public long AssetId { get; set; }

    public long UserId { get; set; }

    public string Comment { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
