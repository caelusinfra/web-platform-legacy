using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationManageAsset
{
    public long Id { get; set; }

    public long AssetId { get; set; }

    public long ActorId { get; set; }

    public int Action { get; set; }

    public DateTime CreatedAt { get; set; }
}
