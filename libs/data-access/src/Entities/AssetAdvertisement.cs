using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetAdvertisement
{
    public long Id { get; set; }

    public long TargetId { get; set; }

    public short TargetType { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public short AdvertisementType { get; set; }

    public long AdvertisementAssetId { get; set; }

    public string Name { get; set; } = null!;

    public long ImpressionsAll { get; set; }

    public long ClicksAll { get; set; }

    public long BidAmountTixAll { get; set; }

    public long BidAmountRobuxAll { get; set; }

    public long ImpressionsLastRun { get; set; }

    public long ClicksLastRun { get; set; }

    public long BidAmountRobuxLastRun { get; set; }

    public long BidAmountTixLastRun { get; set; }
}
