using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Models;
using MultiGetEntry = Aisaka.Dto.Assets.MultiGetEntry;
using Aisaka.Services.Exceptions;

namespace Aisaka.Web.Controllers.Catalog
{
    [ApiController]
    [Route("/v1")]
    [Host("catalog.caelus.lol")]
    public class CatalogControllerV1 : ControllerBase
    {
        [HttpGet("categories")]
        public dynamic GetCategories()
        {
            return new
            {
                Featured = 0,
                All = 1,
                Collectibles = 2,
                Clothing = 3,
                BodyParts = 4,
                Gear = 5,
                Models = 6,
                Plugins = 7,
                Decals = 8,
                Audio = 9,
                Meshes = 10,
                Accessories = 11,
                AvatarAnimations = 12,
                CommunityCreations = 13,
                Video = 14,
                Recommended = 15,
            };
        }

        [HttpGet("subcategories")]
        public dynamic GetSubcategories()
        {
            return new
            {
                Featured = 0,
                All = 1,
                Collectibles = 2,
                Clothing = 3,
                BodyParts = 4,
                Gear = 5,
                Models = 6,
                Plugins = 7,
                Decals = 8,
                Hats = 9,
                Faces = 10,
                Packages = 11,
                Shirts = 12,
                Tshirts = 13,
                Pants = 14,
                Heads = 15,
                Audio = 16,
                RobloxCreated = 17,
                Meshes = 18,
                Accessories = 19,
                HairAccessories = 20,
                FaceAccessories = 21,
                NeckAccessories = 22,
                ShoulderAccessories = 23,
                FrontAccessories = 24,
                BackAccessories = 25,
                WaistAccessories = 26,
                AvatarAnimations = 27,
                ClimbAnimations = 28,
                FallAnimations = 30,
                IdleAnimations = 31,
                JumpAnimations = 32,
                RunAnimations = 33,
                SwimAnimations = 34,
                WalkAnimations = 35,
                AnimationPackage = 36,
                Bundles = 37,
                AnimationBundles = 38,
                EmoteAnimations = 39,
                CommunityCreations = 40,
                Video = 41,
                Recommended = 51,
            };
        }

        [HttpGet("catalog/metadata")]
        public dynamic GetCatalogMetadata()
        {
            return new
            {
                numberOfCatalogItemsToDisplayOnSplash = 25,
                numberOfCatalogItemsToDisplayOnSplashOnPhone = 15,
                isCatalogSortsFromApiEnabled = false,
                is3dInEachItemCardAbTestingEnabled = false,
                is3dInEachItemCardEnabled = false,
                timeoutOn3dThumbnailRequestInMs = 0,
                isNewRobuxIconEnabled = true,
                isPremiumPriceOnItemTilesEnabled = false,
                isPremiumIconOnItemTilesEnabled = true,
                isPremiumSortEnabled = true
            };
        }

        [HttpPost("catalog/items/details")]
        public async Task<ActionResult<RobloxCollection<MultiGetEntry>>> MultiGetItemDetails([Required, FromBody] WebsiteModels.Catalog.MultiGetRequest request)
        {
            var ip = GetIP("CatalogItemDetailsMulti");
            if (!await services.cooldown.TryIncrementBucketCooldown($"CatalogItemDetailsMulti:{ip}", 15, TimeSpan.FromMinutes(1)))
                return StatusCode(429);
            var result = await services.assets.MultiGetInfoById(request.items.Select(c => c.id));
            return new RobloxCollection<MultiGetEntry>()
            {
                data = result,
            };
        }

        [HttpGet("catalog/items/{itemId}/details")]
        public async Task<ActionResult<dynamic>> GetCatalogItemDetails(long itemId, [FromQuery(Name = "itemType")] string? itemType = null)
        {
            var ip = GetIP("CatalogItemDetails");
            if (!await services.cooldown.TryIncrementBucketCooldown($"CatalogItemDetails:{ip}", 30, TimeSpan.FromMinutes(1)))
                return StatusCode(429);
            try
            {
                var details = await services.assets.GetAssetCatalogInfo(itemId);

                var owned = false;
                if (safeUserSession != null)
                {
                    var userAssets = await services.users.GetUserAssets(safeUserSession.userId, itemId);
                    owned = userAssets.Any();
                }

                var resellers = await services.users.GetResellers(itemId);
                var hasResellers = resellers != null && resellers.Any();

                return new
                {
                    itemCreatedUtc = details.createdAt,
                    expectedSellerId = details.creatorTargetId,
                    owned = owned,
                    isPurchasable = details.isForSale,
                    id = details.id,
                    productId = details.id,
                    itemType = itemType ?? "Asset",
                    assetType = (int)details.assetType,
                    name = details.name,
                    description = details.description,
                    itemStatus = new List<object>(),
                    itemRestrictions = details.itemRestrictions,
                    creatorType = details.creatorType.ToString(),
                    creatorTargetId = details.creatorTargetId,
                    creatorName = details.creatorName,
                    price = details.price,
                    lowestPrice = details.lowestPrice,
                    unitsAvailableForConsumption = details.unitsAvailableForConsumption,
                    favoriteCount = details.favoriteCount,
                    offSaleDeadline = details.offsaleDeadline,
                    totalQuantity = details.serialCount,
                    hasResellers = hasResellers
                };
            }
            catch (RecordNotFoundException)
            {
                return NotFound();
            }
        }

        [HttpGet("asset-to-category")]
        public dynamic GetAssetToCategory()
        {
            return new Dictionary<int, int>()
            {
                {8,11},
                {41,11},
                {42,11},
                {43,11},
                {44,11},
                {45,11},
                {46,11},
                {47,11},
                {53,12},
                {55,12},
                {50,12},
                {52,12},
                {51,12},
                {54,12},
                {48,12},
                {18,4},
                {17,4},
                {19,5},
                {12,3},
                {11,3},
                {2,3},
                {3,9},
                {62,14},
                {13,8},
                {10,6},
                {40,10},
                {38,7},
            };
        }

        [HttpGet("asset-to-subcategory")]
        public dynamic GetAssetToSubcategory()
        {
            return new Dictionary<int, int>()
            {
                {2,13},
                {3,16},
                {8,9},
                {10,6},
                {11,12},
                {12,14},
                {13,8},
                {17,15},
                {18,10},
                {19,5},
                {38,7},
                {40,18},
                {41,20},
                {42,21},
                {43,22},
                {44,23},
                {45,24},
                {46,25},
                {47,28},
                {48,28},
                {50,30},
                {51,31},
                {52,32},
            };
        }

        //TODO(swag): reod
        [HttpGet("bundles/{bundleId:long}/details")]
        public dynamic GetBundleDetails(long bundleId)
        {
            return Redirect($"https://catalog.roblox.com/v1/bundles/{bundleId}/details");
        }
    }
}