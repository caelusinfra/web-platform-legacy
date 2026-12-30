using Microsoft.AspNetCore.Mvc;
using Aisaka.Services;
using Aisaka.Services.App.FeatureFlags;
using ServiceProvider = Aisaka.Services.ServiceProvider;

namespace Aisaka.Web.Controllers.Avatar
{
    [ApiController]
    [Route("/v1/users")]
    [Host("avatar.caelus.lol")]
    public class UsersControllerV1 : ControllerBase
    {
        private void FeatureCheck()
        {
            FeatureFlags.FeatureCheck(FeatureFlag.AvatarsEnabled);
        }

        [HttpGet("{userId:long}/outfits")]
        public async Task<dynamic> GetUserOutfits(long userId, int itemsPerPage, int page)
        {
            FeatureCheck();
            var offset = itemsPerPage * page - itemsPerPage;
            var result = (await services.avatar.GetUserOutfits(userId, itemsPerPage, offset)).ToList();
            return new
            {
                filteredCount = 0,
                data = result,
                total = result.Count,
            };
        }

        [HttpGet("{userId:long}/avatar")]
        public async Task<dynamic> GetAvatar(long userId)
        {
            return await AvatarResponse.Build(userId, services.avatar, services.assets);
        }

        [HttpGet("{userId:long}/inventory")]
        public async Task<dynamic> GetInventoryAssetIds(long userId, [FromQuery] Models.Assets.Type? assetType = null)
        {
            FeatureCheck();

            using var inventory = ServiceProvider.GetOrCreate<InventoryService>();

            // Check if the requesting user can view this inventory
            var contextUserId = userSession?.userId ?? 0;
            var canView = await inventory.CanViewInventory(userId, contextUserId);

            if (!canView)
            {
                return new { data = new object[] { } };
            }

            // Get collectible inventory items (limited and limited U only)
            // Each copy/serial will appear as a separate entry
            var inventoryItems = await inventory.GetCollectibleInventory(userId, assetType, "asc", 10000, 0);
            var assetIds = inventoryItems.Select(item => item.assetId).ToList();

            return new { data = assetIds };
        }
    }
}