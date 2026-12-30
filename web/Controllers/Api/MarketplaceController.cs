using Microsoft.AspNetCore.Mvc;
using Aisaka.Services.Exceptions;

namespace Aisaka.Web.Controllers.Api
{
    [ApiController]
    [Route("/marketplace")]
    [Host("api.caelus.lol")]
    public class MarketplaceController : ControllerBase
    {
        [HttpGet("productinfo")]
        public async Task<dynamic> GetProductInfo(long assetId)
        {
            try
            {
                var details = await services.assets.GetAssetCatalogInfo(assetId);
                long remaining = 0;

                if (details.itemRestrictions.Contains("Limited") ||
                    details.itemRestrictions.Contains("LimitedUnique"))
                {
                    var resale = await services.assets.GetResaleData(assetId);
                    remaining = resale.numberRemaining;
                }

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
                    Remaining = remaining,
                    MinimumMembershipLevel = 0
                };
            }
            catch (RecordNotFoundException)
            {
                return Redirect($"https://economy.roblox.com/v2/assets/{assetId}/details");
            }
        }
    }
}