using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserConversationMessageRead
{
    public long ConversationId { get; set; }

    public long UserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
