using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserFollowing
{
    public long Id { get; set; }

    public long UserIdBeingFollowed { get; set; }

    public long UserIdWhoIsFollowing { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
