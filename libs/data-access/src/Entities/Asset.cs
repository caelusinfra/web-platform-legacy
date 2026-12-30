using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class Asset
{
    public long? RobloxAssetId { get; set; }

    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public short AssetType { get; set; }

    public short AssetGenre { get; set; }

    public short CreatorType { get; set; }

    public long CreatorId { get; set; }

    public short ModerationStatus { get; set; }

    public bool IsForSale { get; set; }

    public long? PriceRobux { get; set; }

    public long? PriceTix { get; set; }

    public bool IsLimited { get; set; }

    public bool IsLimitedUnique { get; set; }

    public long? SerialCount { get; set; }

    public long SaleCount { get; set; }

    public DateTime? OffsaleAt { get; set; }

    public long? RecentAveragePrice { get; set; }

    public bool CommentsEnabled { get; set; }

    public bool Is18Plus { get; set; }

    public virtual AssetGamepass? AssetGamepass { get; set; }
}
