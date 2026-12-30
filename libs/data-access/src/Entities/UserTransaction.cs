using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserTransaction
{
    public long Id { get; set; }

    public int Type { get; set; }

    public int CurrencyType { get; set; }

    public long Amount { get; set; }

    public long UserIdOne { get; set; }

    public long UserIdTwo { get; set; }

    public DateTime CreatedAt { get; set; }

    public long? AssetId { get; set; }

    public long? UserAssetId { get; set; }

    public int? SubType { get; set; }

    public string? OldUsername { get; set; }

    public string? NewUsername { get; set; }

    public long? GroupIdOne { get; set; }

    public long? GroupIdTwo { get; set; }
}
