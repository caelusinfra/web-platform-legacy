using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserOutfit
{
    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public long UserId { get; set; }

    public string? ThumbnailUrl { get; set; }

    public int AvatarType { get; set; }

    public double ScaleHeight { get; set; }

    public double ScaleWidth { get; set; }

    public double ScaleHead { get; set; }

    public double ScaleDepth { get; set; }

    public double ScaleProportion { get; set; }

    public double ScaleBodyType { get; set; }

    public int HeadColorId { get; set; }

    public int TorsoColorId { get; set; }

    public int RightArmColorId { get; set; }

    public int LeftArmColorId { get; set; }

    public int RightLegColorId { get; set; }

    public int LeftLegColorId { get; set; }

    public string? HeadshotThumbnailUrl { get; set; }

    public DateTime CreatedAt { get; set; }
}
