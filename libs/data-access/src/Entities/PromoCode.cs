using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class PromoCode
{
    public long Id { get; set; }
    public string Code { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
