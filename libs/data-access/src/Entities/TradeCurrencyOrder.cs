using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class TradeCurrencyOrder
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public long StartAmount { get; set; }

    public long Balance { get; set; }

    public long ExchangeRate { get; set; }

    public int SourceCurrency { get; set; }

    public int DestinationCurrency { get; set; }

    public bool IsClosed { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? ClosedAt { get; set; }
}
