using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AbuseReport
{
    public string Id { get; set; } = null!;

    public long UserId { get; set; }

    public long? AuthorId { get; set; }

    public int ReportReason { get; set; }

    public int ReportStatus { get; set; }

    public string ReportMessage { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
