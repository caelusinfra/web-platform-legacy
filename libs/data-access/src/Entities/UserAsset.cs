using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserAsset
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long AssetId { get; set; }

    public long? Serial { get; set; }

    public long Price { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
