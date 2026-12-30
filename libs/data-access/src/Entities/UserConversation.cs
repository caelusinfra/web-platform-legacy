using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserConversation
{
    public long Id { get; set; }

    public string? Title { get; set; }

    public long CreatorId { get; set; }

    public int ConversationType { get; set; }

    public DateTime CreatedAt { get; set; }
}
