using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserPreviousUsername
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public string Username { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
