using Microsoft.AspNetCore.Mvc;
using Aisaka.Services.Exceptions;

namespace Aisaka.Web.Controllers.Economy
{
    [ApiController]
    [Route("/v2/assets")]
    [Host("economy.caelus.lol")]
    public class AssetsControllerV2 : ControllerBase
    {
        [HttpGet("{assetId:long}/details")]
        public async Task<dynamic> GetProductInfoNew(long assetId)
        {
            long Remaining = 0;
            var details = await services.assets.GetAssetCatalogInfo(assetId);
            if (details.itemRestrictions.Contains("Limited") || details.itemRestrictions.Contains("LimitedUnique"))
            {
                var resale = await services.assets.GetResaleData(assetId);
                Remaining = resale.numberRemaining;
            }
            try
            {
                // this has gotta be a Type somewhere right
                return new
                {
                    TargetId = details.id,
                    AssetId = details.id,
                    ProductId = details.id,
                    Name = details.name,
                    Description = details.description,
                    AssetTypeId = (int)details.assetType,
                    Creator = new
                    {
                        Id = details.creatorTargetId,
                        Name = details.creatorName,
                        CreatorType = details.creatorType,
                        CreatorTargetId = details.creatorTargetId
                    },
                    IconImageAssetId = 0,
                    Created = details.createdAt,
                    Updated = details.updatedAt,
                    PriceInRobux = details.price,
                    Sales = details.saleCount,
                    IsNew = details.createdAt.Add(TimeSpan.FromDays(1)) < DateTime.Now,
                    IsForSale = details.isForSale,
                    IsPublicDomain = details.isForSale && details.price == 0,
                    IsLimited = details.itemRestrictions.Contains("Limited"),
                    IsLimitedUnique = details.itemRestrictions.Contains("LimitedUnique"),
                    Remaining,
                    MinimumMembershipLevel = 0
                };
            }
            catch (RecordNotFoundException)
            {
                return Redirect($"https://economy.roproxy.com/v2/assets/{assetId}/details");
            }
        }
    }
}