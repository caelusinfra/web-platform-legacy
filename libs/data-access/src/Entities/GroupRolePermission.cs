using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class GroupRolePermission
{
    public long GroupRoleId { get; set; }

    public bool DeleteFromWall { get; set; }

    public bool PostToWall { get; set; }

    public bool InviteMembers { get; set; }

    public bool PostToStatus { get; set; }

    public bool RemoveMembers { get; set; }

    public bool ViewStatus { get; set; }

    public bool ViewWall { get; set; }

    public bool ChangeRank { get; set; }

    public bool AdvertiseGroup { get; set; }

    public bool ManageRelationships { get; set; }

    public bool AddGroupPlaces { get; set; }

    public bool ViewAuditLogs { get; set; }

    public bool CreateItems { get; set; }

    public bool ManageItems { get; set; }

    public bool SpendGroupFunds { get; set; }

    public bool ManageClan { get; set; }

    public bool ManageGroupGames { get; set; }
}
