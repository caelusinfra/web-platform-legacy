using Aisaka.Models.Assets;
using Aisaka.Models.Thumbnails;
using Type = Aisaka.Models.Assets.Type;

namespace Aisaka.Dto.Thumbnails;

public class ThumbnailEntry
{
    public long targetId { get; set; }
    public ThumbnailState state { get; set; }
    public string? imageUrl { get; set; }
    /// <summary>Roblox mobile thumbnail API expects this (cache/version token; may be empty).</summary>
    public string version { get; set; } = "";
}

public class AssetThumbnailEntryDb
{
    public long targetId { get; set; }
    public string? imageUrl { get; set; }
    public ModerationStatus moderationStatus { get; set; }
    public ModerationStatus? thumbnailModerationStatus { get; set; }
    public Type type { get; set; }
}