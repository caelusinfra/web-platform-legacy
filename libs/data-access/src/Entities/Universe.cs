using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class Universe
{
    public long Id { get; set; }

    public long RootAssetId { get; set; }

    public bool IsPublic { get; set; }

    public long CreatorId { get; set; }

    public int CreatorType { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// 1 -&gt; MorphToR6, 2 -&gt; MorphToR6, 3 -&gt; PlayerChoice
    /// </summary>
    public int GameAvatarType { get; set; }

    public virtual ICollection<AssetGamepass> AssetGamepasses { get; set; } = new List<AssetGamepass>();
}
