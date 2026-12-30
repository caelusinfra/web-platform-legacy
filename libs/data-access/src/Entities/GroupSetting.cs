using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class GroupSetting
{
    public long GroupId { get; set; }

    public bool ApprovalRequired { get; set; }

    public bool EnemiesAllowed { get; set; }

    public bool FundsVisible { get; set; }

    public bool GamesVisible { get; set; }
}
