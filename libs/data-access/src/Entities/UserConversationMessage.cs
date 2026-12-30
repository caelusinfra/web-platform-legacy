using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserConversationMessage
{
    public string Id { get; set; } = null!;

    public long ConversationId { get; set; }

    public long UserId { get; set; }

    public string Message { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
}
