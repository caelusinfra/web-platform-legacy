using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class GroupRole
{
    public long Id { get; set; }

    public long GroupId { get; set; }

    public string Name { get; set; } = null!;

    public string Description { get; set; } = null!;

    public int Rank { get; set; }

    public long MemberCount { get; set; }
}
