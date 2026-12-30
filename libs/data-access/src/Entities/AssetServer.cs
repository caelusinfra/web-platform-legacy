using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetServer
{
    public Guid Id { get; set; }

    public long AssetId { get; set; }

    public string Ip { get; set; } = null!;

    public int Port { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string ServerConnection { get; set; } = null!;

    public int Status { get; set; }
}
