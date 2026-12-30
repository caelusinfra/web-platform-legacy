using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetMedium
{
    public long Id { get; set; }

    public int AssetType { get; set; }

    public long AssetId { get; set; }

    public long? MediaAssetId { get; set; }

    public string? MediaVideoHash { get; set; }

    public string? MediaVideoTitle { get; set; }

    public bool IsApproved { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
