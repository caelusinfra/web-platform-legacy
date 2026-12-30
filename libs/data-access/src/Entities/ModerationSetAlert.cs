using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationSetAlert
{
    public long Id { get; set; }

    public long ActorId { get; set; }

    public string? Alert { get; set; }

    public string? AlertUrl { get; set; }

    public DateTime CreatedAt { get; set; }
}
