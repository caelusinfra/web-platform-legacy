using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationBadUsername
{
    public long Id { get; set; }

    public string Username { get; set; } = null!;
}
