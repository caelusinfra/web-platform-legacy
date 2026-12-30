using Type = Aisaka.Models.Assets.Type;

namespace Aisaka.Dto.Games;

public class GameMediaEntry
{
    public Type assetType { get; set; }
    public long? imageId { get; set; }
    /// <summary>Direct CDN URL for <c>universe_thumbnail</c> rows (no child Image asset).</summary>
    public string? imageUrl { get; set; }
    public string? videoHash { get; set; }
    public string? videoTitle { get; set; }
    public bool approved { get; set; }
}