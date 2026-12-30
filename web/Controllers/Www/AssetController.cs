using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Newtonsoft.Json;
using Aisaka.Services;
using Aisaka.Libraries.RobloxApi;
using Aisaka.Web.WebsiteModels.Catalog;
using ServiceProvider = Aisaka.Services.ServiceProvider;
using Type = Aisaka.Models.Assets.Type;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/asset")]
    [Host("www.caelus.lol")]
    public class AssetsController : ControllerBase
    {
        [HttpGet, DisableRateLimiting]
        public async Task<ActionResult> GetAssetById(long id, long? assetversionid = null)
        {
            return Redirect($"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id=" + id + (assetversionid.HasValue ? ("&versionId=" + assetversionid.Value) : ""));
        }

        [HttpPost("batch"), DisableRateLimiting]
        public async Task<IActionResult> AssetBatch([FromBody] List<BatchAssetRequest> request)
        {
            // validate input
            if (request == null || request.Count == 0)
            {
                // return empty list to match expected contract
                return Content(JsonConvert.SerializeObject(new List<AssetDeliveryV1BatchResponse>()), "application/json");
            }

            List<AssetDeliveryV1BatchResponse> assets = new List<AssetDeliveryV1BatchResponse>();

            var details = await services.assets.MultiGetInfoById(request.Select(a => a.assetId));
            var existingAssetIds = details.Select(d => d.id).ToList();

            assets.AddRange(details.SelectMany(d =>
            {
                var matchingRequests = request.Where(r => r.assetId == d.id);
                return matchingRequests.Select(req =>
                {
                    var requestId = req?.requestId ?? Guid.NewGuid().ToString();
                    return CreateAssetResponse(d.assetType, requestId, $"{Configuration.BaseUrl}/v1/asset/?id={d.id}");
                });
            }));

            var robloxAssetRequest = request.Where(r => !existingAssetIds.Contains(r.assetId)).ToList();
            if (robloxAssetRequest.Count > 0)
            {

                using var robloxAssetService = ServiceProvider.GetOrCreate<RobloxAssetService>();
                var robloxAssets = await robloxAssetService.GetAssetsInBulk(robloxAssetRequest, 1818);
                assets.AddRange(robloxAssets);
            }

            return Content(JsonConvert.SerializeObject(assets), "application/json");
        }
        private static AssetDeliveryV1BatchResponse CreateAssetResponse(Type assetType, string requestId, string? location)
        {
            return new AssetDeliveryV1BatchResponse
            {
                location = location,
                requestId = requestId,
                IsHashDynamic = false,
                IsCopyrightProtected = false,
                isArchived = false,
                assetTypeId = (int)assetType
            };
        }

        // deprecated april 2022
        [HttpPost("toggle-profile")]
        public async Task<dynamic> AddAssetToProfile([Required, FromBody] AddToProfileCollectionsRequest request)
        {
            var currentCollection = (await services.inventory.GetCollections(safeUserSession.userId)).ToList();
            if (request.addToProfile)
            {
                var ownsItem = await services.users.GetUserAssets(safeUserSession.userId, request.assetId);
                if (!ownsItem.Any())
                    return new
                    {
                        isValid = false,
                        data = new { },
                        error = "You do not own this item",
                    };

                if (!currentCollection.Contains(request.assetId))
                {
                    await services.inventory.SetCollections(safeUserSession.userId, currentCollection.Prepend(request.assetId).Distinct());
                }   
            }
            else
            {
                currentCollection.RemoveAll(c => c == request.assetId);
                await services.inventory.SetCollections(safeUserSession.userId, currentCollection);
            }

            return new
            {
                isValid = true,
                data = new { },
                error = "",
            };
        }
    }
}