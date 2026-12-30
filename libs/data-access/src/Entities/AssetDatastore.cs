using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetDatastore
{
    public long Id { get; set; }

    public long AssetId { get; set; }

    public long UniverseId { get; set; }

    public string Scope { get; set; } = null!;

    public string Key { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string Value { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
