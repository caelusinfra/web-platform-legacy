using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Assets;
using Aisaka.Models;
using Aisaka.Models.Assets;
using Aisaka.Web.WebsiteModels.Catalog;

namespace Aisaka.Web.Controllers.ItemConfiguration
{
    [ApiController]
    [Route("/v1/creations")]
    [Host("itemconfiguration.caelus.lol")]
    public class CreationsControllerV1 : ControllerBase
    {
        [HttpPost("get-asset-details")]
        public async Task<dynamic> MultiGetAssetDetails([Required, FromBody] MultiGetAssetDetailsRequest request)
        {
            return await services.assets.MultiGetAssetDeveloperDetails(request.assetIds);
        }

        [HttpGet("get-assets")]
        public async Task<RobloxCollectionPaginated<CreationEntry>> GetUserCreations(Models.Assets.Type assetType, int limit = 10, string? cursor = null, long? groupId = null, long? universeId = null)
        {
            var offset = int.Parse(cursor ?? "0");
            if (limit is > 100 or < 1) limit = 10;
            List<CreationEntry> result;
            if (groupId == null || groupId.Value == 0)
            {
                result = (await services.assets.GetCreations(CreatorType.User, safeUserSession.userId, assetType, offset, limit, universeId)).ToList();
            }
            else
            {
                result = (await services.assets.GetCreations(CreatorType.Group, groupId.Value, assetType, offset, limit, universeId)).ToList();
            }
            return new()
            {
                nextPageCursor = result.Count >= limit ? (offset + limit).ToString() : null,
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                data = result,
            };
        }
    }
}