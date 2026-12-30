using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserIdentifierHash
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public string IdentifierType { get; set; } = null!;

    public string Hash { get; set; } = null!;

    public DateTime FirstSeen { get; set; }

    public DateTime LastSeen { get; set; }

    public long HitCount { get; set; }
}
