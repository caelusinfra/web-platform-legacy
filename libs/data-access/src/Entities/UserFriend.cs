using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserFriend
{
    public long Id { get; set; }

    public long UserIdOne { get; set; }

    public long UserIdTwo { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
