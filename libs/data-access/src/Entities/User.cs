using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class User
{
    public long Id { get; set; }

    public string Username { get; set; } = null!;

    public string Password { get; set; } = null!;

    public int Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? Description { get; set; }

    public DateTime OnlineAt { get; set; }

    public DateTime? SessionExpiredAt { get; set; }

    public string? DisplayName { get; set; }
}
