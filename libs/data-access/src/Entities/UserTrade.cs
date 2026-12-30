using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserTrade
{
    public long Id { get; set; }

    public long UserIdOne { get; set; }

    public long UserIdTwo { get; set; }

    public long? UserIdOneRobux { get; set; }

    public long? UserIdTwoRobux { get; set; }

    public int Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }
}
