using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class PromoCodeRedemption
{
    public long Id { get; set; }
    public long PromoCodeID { get; set; }
    public long UserID { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
