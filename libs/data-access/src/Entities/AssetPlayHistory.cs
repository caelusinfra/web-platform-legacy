using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetPlayHistory
{
    public long Id { get; set; }

    public long AssetId { get; set; }

    public long UserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? EndedAt { get; set; }
}
