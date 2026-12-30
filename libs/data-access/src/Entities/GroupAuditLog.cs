using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class GroupAuditLog
{
    public long Id { get; set; }

    public long GroupId { get; set; }

    public long UserId { get; set; }

    public int Action { get; set; }

    public long? NewOwnerUserId { get; set; }

    public long? OldRoleId { get; set; }

    public long? NewRoleId { get; set; }

    public long? UserIdRangeChange { get; set; }

    public long? RoleSetId { get; set; }

    public int? OldRank { get; set; }

    public int? NewRank { get; set; }

    public string? OldName { get; set; }

    public string? NewName { get; set; }

    public string? OldDescription { get; set; }

    public string? NewDescription { get; set; }

    public string? PostDesc { get; set; }

    public long? PostUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public long? FundRecipientUserId { get; set; }

    public long? CurrencyAmount { get; set; }

    public int? CurrencyType { get; set; }
}
