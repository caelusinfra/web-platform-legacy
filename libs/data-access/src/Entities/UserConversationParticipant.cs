using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserConversationParticipant
{
    public long ConversationId { get; set; }

    public long UserId { get; set; }

    public DateTime CreatedAt { get; set; }
}
