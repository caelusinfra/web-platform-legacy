using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class PromoCodeAward
{
    public long Id { get; set; }
    public long PromoCodeID { get; set; }
    public int AwardType { get; set; }
    // paranoia: if AwardType is robux, then awardValue is the amount of robux to award. If AwardType is item, then AwardValue is the asset id to award.
    public long AwardValue { get; set; } 
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
