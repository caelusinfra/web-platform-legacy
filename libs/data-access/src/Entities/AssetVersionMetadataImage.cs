using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetVersionMetadataImage
{
    public long AssetVersionId { get; set; }

    public int ImageFormat { get; set; }

    public int ResolutionX { get; set; }

    public int ResolutionY { get; set; }

    public int SizeBytes { get; set; }

    public string Hash { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
}
