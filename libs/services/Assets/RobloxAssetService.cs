using Aisaka.Libraries.RobloxApi;
using Aisaka.Logging;
using Aisaka.Exceptions;
using Aisaka.Services.Exceptions;
namespace Aisaka.Services;

public class RobloxAssetService : ServiceBase, IService
{
    private string GetAssetCacheKey(long id)
    {
        return "roblox_assets_cache:" + id;
    }
    public async Task<string> GetAssetById(long id, long placeId = 0)
    {
        var location = await GetAssetInCacheById(id);
        if (location is not null)
            return location;
        // We didn't find the asset in cache, let's get it
        using var games = ServiceProvider.GetOrCreate<GamesService>(this);
        // Get the Roblox place ID for the given place ID this is for impersonation
        long robloxPlaceId = await games.GetRobloxPlaceIdForPlace(placeId);
        
        RobloxApi robloxApi = new RobloxApi();
        // Now we request asset delivery for the asset with our roblox place id
        var assetDelivery = await robloxApi.GetAssetById(id, robloxPlaceId);
        if (assetDelivery is null)
            throw new RecordNotFoundException($"Asset {id} not found");

        // Set the asset in cache
        await SetAssetInCacheById(id, assetDelivery.location);

        return assetDelivery.location;
    }
    // TODO: Caching
    public async Task<IEnumerable<AssetDeliveryV1BatchResponse>> GetAssetsInBulk(List<BatchAssetRequest> assets, long placeId)
    {
        long robloxPlaceId = 1818;

        return await RobloxApi.GetAssetsFromBatch(assets, robloxPlaceId);
    }

    private async Task<string?> GetAssetInCacheById(long id)
    {
        return await redis.StringGetAsync(GetAssetCacheKey(id));
    }

    private async Task SetAssetInCacheById(long id, string location)
    {
        // Cache for 4 hours (not 2 days as the comment says)
        await redis.StringSetAsync(GetAssetCacheKey(id), location, TimeSpan.FromHours(4));
    }

    public bool IsReusable()
    {
        return true;
    }

    public bool IsThreadSafe()
    {
        return true;
    }
}