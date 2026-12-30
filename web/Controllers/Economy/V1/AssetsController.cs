using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Assets;
using Aisaka.Dto.Users;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models.Assets;
using Aisaka.Services.App.FeatureFlags;
using BadRequestException = Aisaka.WebCore.Exceptions.BadRequestException;

namespace Aisaka.Web.Controllers.Economy
{
    [ApiController]
    [Route("/v1/assets")]
    [Host("economy.caelus.lol")]
    public class AssetsControllerV1 : ControllerBase
    {
        private void FeatureCheck()
        {
            FeatureFlags.FeatureCheck(FeatureFlag.EconomyEnabled);
        }

        [HttpGet("{assetId}/users/{userId}/resellable-copies")]
        public async Task<dynamic> GetUserResellableCopiesOfAsset(long userId, long assetId)
        {
            FeatureCheck();
            if (userId != safeUserSession.userId)
                throw new ForbiddenException();

            var entries = await services.users.GetUserAssets(userId, assetId);
            return new
            {
                data = entries.Select(c =>
                {
                    return new
                    {
                        userAssetId = c.userAssetId,
                        seller = new
                        {
                            id = safeUserSession.userId,
                            name = safeUserSession.username,
                            type = CreatorType.User,
                        },
                        price = c.price,
                        serialNumber = c.serial,
                    };
                }),
            };
        }

        [HttpPatch("{assetId}/resellable-copies/{userAssetId}")]
        public async Task SetPriceOfUserAsset(long assetId, long userAssetId, [Required, FromBody] SetPriceRequest request)
        {
            FeatureCheck();
            // Confirm the user actually owns the item
            var ownedItems = await services.users.GetUserAssets(safeUserSession.userId, assetId);
            var isOwned = ownedItems.ToList().Find(c => c.userAssetId == userAssetId);
            if (isOwned == null)
                throw new ForbiddenException();
            // Confirm item can be sold
            var details = await services.assets.GetAssetCatalogInfo(assetId);
            if (details.itemRestrictions == null || details.isForSale || !details.itemRestrictions.Contains("Limited") && !details.itemRestrictions.Contains("LimitedUnique"))
            {
                // Item cannot be sold at this time
                throw new BadRequestException();
            }
            // Update price
            await services.users.SetPriceOfUserAsset(userAssetId, safeUserSession.userId, request.price);
        }

        [HttpGet("{assetId:long}/resellers")]
        public async Task<dynamic> GetResellers(long assetId)
        {
            FeatureCheck();
            var result = await services.users.GetResellers(assetId);
            return new
            {
                nextPageCursor = (string?)null,
                previousPageCursor = (string?)null,
                data = result.Select(c => new
                {
                    userAssetId = c.userAssetId,
                    seller = new
                    {
                        id = c.userId,
                        type = CreatorType.User,
                        name = c.username,
                    },
                    price = c.price,
                    serialNumber = c.serialNumber,
                }),
            };
        }

        [HttpGet("{assetId:long}/resale-data")]
        public async Task<AssetResaleData> GetResaleData(long assetId)
        {
            FeatureCheck();
            return await services.assets.GetResaleData(assetId);
        }


    }
}