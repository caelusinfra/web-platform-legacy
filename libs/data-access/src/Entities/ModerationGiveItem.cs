using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationGiveItem
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long AuthorUserId { get; set; }

    public long UserAssetId { get; set; }

    public long? UserIdFrom { get; set; }

    public DateTime CreatedAt { get; set; }
}
