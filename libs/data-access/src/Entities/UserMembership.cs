using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserMembership
{
    public long UserId { get; set; }

    public int MembershipType { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
