using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetServerPlayer
{
    public Guid ServerId { get; set; }

    public long UserId { get; set; }

    public long AssetId { get; set; }
}
