using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserInvite
{
    public string Id { get; set; } = null!;

    public long? UserId { get; set; }

    public long? AuthorId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
