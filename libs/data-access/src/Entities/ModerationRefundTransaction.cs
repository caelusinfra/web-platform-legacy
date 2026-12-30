using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class ModerationRefundTransaction
{
    public long Id { get; set; }

    public long TransactionId { get; set; }

    public long ActorId { get; set; }

    public long UserIdOne { get; set; }

    public long UserIdTwo { get; set; }

    public long? AssetId { get; set; }

    public long? UserAssetId { get; set; }

    public long Amount { get; set; }

    public int CurrencyType { get; set; }

    public DateTime CreatedAt { get; set; }
}
