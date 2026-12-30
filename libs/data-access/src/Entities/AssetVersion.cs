using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetVersion
{
    public long Id { get; set; }

    public long AssetId { get; set; }

    public int VersionNumber { get; set; }

    public string? ContentUrl { get; set; }

    public long CreatorId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public long? ContentId { get; set; }
}
