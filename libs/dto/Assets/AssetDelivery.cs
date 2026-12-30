using Aisaka.Models.Assets;
using Type = Aisaka.Models.Assets.Type;

namespace Aisaka.Dto.Assets;

public class AssetDeliveryInfo
{
    public Type assetType { get; set; }
    public ModerationStatus moderationStatus { get; set; }
    public CreatorType creatorType { get; set; }
    public long creatorTargetId { get; set; }
    public string? contentUrl { get; set; }
    public long contentId { get; set; }
}
