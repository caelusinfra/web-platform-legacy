using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.WebCore.Exceptions;
using Aisaka.Web.WebsiteModels.Catalog;
using Type = Aisaka.Models.Assets.Type;

namespace Aisaka.Web.Controllers.ItemConfiguration
{
    [ApiController]
    [Route("/v1/assets")]
    [Host("itemconfiguration.caelus.lol")]
    public class AssetsControllerV1 : ControllerBase
    {
        [HttpGet("{assetId:long}/get-selling-fee")]
        public dynamic GetSellingFee()
        {
            return new
            {
                price = 0,
            };
        }

        [HttpPost("{assetId:long}/update")]
        public async Task UpdateAssetNoOp(long assetId)
        {
            return;
        }

        [HttpPost("{assetId:long}/update-price")]
        public async Task UpdateAssetPrice(long assetId, [Required, FromBody] UpdateAssetPriceRequest request)
        {

            if (request.priceInRobux != 0 && (request.priceInRobux is > 1000000 or < 2))
            {
                throw new BadRequestException(0, "Bad robux price");
            }

            var details = await services.assets.GetAssetCatalogInfo(assetId);
            if (!sellableAssetTypes.Contains(details.assetType))
            {
                if (!freeAssetTypes.Contains(details.assetType))
                {
                    throw new BadRequestException(0, "Bad asset type");
                }
                if (request.priceInRobux != null)
                    request.priceInRobux = 0;
            }

            // Both null mean not for sale
            var isForSale = request.priceInRobux != null;

            await services.assets.ValidatePermissions(assetId, safeUserSession.userId);
            await services.assets.UpdateAssetMarketInfo(assetId, isForSale, false, false, null, null);
            await services.assets.SetItemPrice(assetId, request.priceInRobux);
        }

        [HttpPost("{assetId:long}/release")]
        public async Task ReleaseAsset(long assetId)
        {
            await services.assets.ValidatePermissions(assetId, userSession.userId);
            // services/api/src/controllers/proxy/v1/ItemConfiguration.ts:75
            throw new NotImplementedException();
        }

        private readonly Type[] sellableAssetTypes = {
            Type.Shirt,
            Type.Pants,
            Type.TeeShirt,
        };

        private readonly Type[] freeAssetTypes =
        {
            Type.Animation,
            Type.Image,
            Type.Decal,
            Type.Image,
            Type.Mesh,
            Type.Model,
            Type.SolidModel,
        };
    }
}