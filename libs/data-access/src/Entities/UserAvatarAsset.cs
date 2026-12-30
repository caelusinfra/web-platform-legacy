using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserAvatarAsset
{
    public long UserId { get; set; }

    public long AssetId { get; set; }
}
