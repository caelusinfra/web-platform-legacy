using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class TradeCurrencyLog
{
    public long Id { get; set; }

    public long OrderId { get; set; }

    public long UserId { get; set; }

    public long SourceAmount { get; set; }

    public long DestinationAmount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
