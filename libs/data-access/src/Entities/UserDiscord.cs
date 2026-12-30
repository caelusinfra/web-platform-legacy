using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserDiscord
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long DiscordId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
