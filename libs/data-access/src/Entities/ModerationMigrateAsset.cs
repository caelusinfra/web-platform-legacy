using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationMigrateAsset
{
    public long Id { get; set; }

    public long AssetId { get; set; }

    public long RobloxAssetId { get; set; }

    public long ActorId { get; set; }

    public DateTime CreatedAt { get; set; }
}
