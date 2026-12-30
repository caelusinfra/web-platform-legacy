using Microsoft.AspNetCore.Mvc;
using Aisaka.Models.Assets;

namespace Aisaka.Web.Controllers.Catalog
{
    [ApiController]
    [Route("/v1/recommendations")]
    [Host("catalog.caelus.lol")]
    public class RecommendationsControllerV1 : ControllerBase
    {
        [HttpGet("asset/{assetTypeId}")]
        public async Task<dynamic> GetRecommendations(Models.Assets.Type assetTypeId, long contextAssetId, int numItems)
        {
            var result = await services.assets.GetRecommendedItems(assetTypeId, contextAssetId, numItems);
            return new
            {
                data = result.Select(c => new
                {
                    item = new
                    {
                        assetId = c.assetId,
                        name = c.name,
                        price = c.price,
                        premiumPrice = (int?)null,
                        absoluteUrl = $"/catalog/{c.assetId}/--",
                    },
                    creator = new
                    {
                        creatorId = c.creatorId,
                        creatorType = c.creatorType,
                        name = c.creatorName,
                        creatorProfileLink = c.creatorType == CreatorType.User
                            ? $"/users/{c.creatorId}/profile"
                             : $"/groups/{c.creatorId}/--",
                    },
                    product = new
                    {
                        id = c.assetId,
                        priceInRobux = c.price,
                        isForsale = c.isForSale,
                        isPublicDomain = false, // todo
                        isResellable = c.isLimited || c.isLimitedUnique,
                        c.isLimited,
                        c.isLimitedUnique,
                        isRental = false,
                        bcRequirement = 0,
                        totalPrivateSales = 0, // todo = what is this?
                        offsaleDeadline = c.offsaleDeadline,
                        noPriceText = (c.isLimited || c.isLimitedUnique && !c.isForSale) ? "No Resellers" : null,
                        // below is intentionally empty
                        sellerId = 0,
                        sellerName = (string?)null,
                        lowestPrivateSaleUserAssetId = (int?)null,
                        isXboxExclusiveItem = false,
                    },
                }),
            };
        }

        [HttpGet("metadata")]
        public dynamic GetRecommendationsMetadata(string? page)
        {
            var displayed = 0;
            var retrieved = 0;
            var subject = "assets";

            if (page == "Avatar")
            {
                displayed = 5;
                retrieved = 50;
                subject = "avatar";
            }
            else if (page == "Inventory")
            {
                displayed = 6;
                retrieved = 50;
                subject = "user-inventory";
            }
            else if (page == "CatalogItem")
            {
                displayed = 7;
                retrieved = 50;
            }

            return new
            {
                numOfRecommendationsDisplayed = displayed,
                numOfRecommendationsRetrieved = retrieved,
                subject,
                isV2EndpointEnabled = false,
            };
        }
    }
}