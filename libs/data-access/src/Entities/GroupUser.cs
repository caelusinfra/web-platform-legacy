using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class GroupUser
{
    public long Id { get; set; }

    public long GroupRoleId { get; set; }

    public long UserId { get; set; }
}
