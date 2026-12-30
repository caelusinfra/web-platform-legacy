using Aisaka.Dto.Assets;

namespace Aisaka.Services;

public class AssetDeliveryInfoCache : GenericMemoryCache<long, AssetDeliveryInfo>
{
    public AssetDeliveryInfoCache() : base(TimeSpan.FromMinutes(1))
    {
    }
}
