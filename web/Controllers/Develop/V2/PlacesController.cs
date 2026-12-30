using Microsoft.AspNetCore.Mvc;
using Aisaka.Services.Exceptions;
using Aisaka.WebCore.Exceptions;
using Aisaka.WebCore.Attributes;
using System.Text.Json.Serialization;

namespace Aisaka.Web.Controllers.Develop
{
    
    [ApiController]
    [Route("/v2/places")]
    [Host("develop.caelus.lol")]
    public class PlacesControllerV2 : ControllerBase
    {
        [HttpGet("{placeId:long}")]
        public async Task<dynamic> GetPlace(long placeId)
        {
            var assetInfo = (await services.games.MultiGetPlaceDetails(new[] { placeId })).First();
            var isRootPlace = await services.games.GetRootPlaceId(assetInfo.universeId) == placeId;
            var latestVersion = await services.assets.GetLatestAssetVersion(placeId);

            return new
            {
               maxPlayerCount = assetInfo.maxPlayerCount,
               socialSlotType = "None",
               customSocialSlotsCount = 0,
               allowCopying = true,
               currentSavedVersion = latestVersion.assetVersionId,
               isAllGenresAllowed = true,
               allowedGearTypes = new int[] { 0 },
               maxPlayersAllowed = assetInfo.maxPlayerCount,
               created = assetInfo.created,
               updated = assetInfo.updated,
               id = placeId,
               universeId = assetInfo.universeId,
               name = assetInfo.name,
               description = assetInfo.description,
               isRootPlace = isRootPlace, 
            };
        }
    }
}