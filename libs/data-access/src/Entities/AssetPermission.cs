using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class AssetPermission
{
    public long Id { get; set; }

    public long UniverseId { get; set; }

    public long UserId { get; set; }

    /// <summary>
    /// 0 -&gt; Play (aka when game privated)
    /// 1 -&gt; Edit
    /// </summary>
    public short PermissionType { get; set; }
}
