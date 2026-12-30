using Microsoft.AspNetCore.Mvc;
using Aisaka.Services.Exceptions;
using Aisaka.WebCore.Exceptions;
using Aisaka.WebCore.Attributes;
using System.Text.Json.Serialization;

namespace Aisaka.Web.Controllers.Develop
{
    public class PlaceConfigurationRequest
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
    }
    
    [ApiController]
    [Route("/v1/places")]
    [Host("develop.caelus.lol")]
    public class PlacesControllerV1 : ControllerBase
    {
        [HttpPost("{placeId:long}")]
        public async Task<dynamic> ConfiguratePlace(long placeId, [FromBody] PlaceConfigurationRequest request)
        {
            await services.assets.ValidatePermissions(placeId, safeUserSession.userId);

            var assetInfo = (await services.assets.MultiGetAssetDeveloperDetails(new[] { placeId })).First();
           
            if (request.Name != string.Empty)
            {
                await services.assets.UpdateAsset(placeId, assetInfo.description, request.Name, assetInfo.genres.First(),
                    assetInfo.isCopyingAllowed, assetInfo.enableComments);
            }

            if (request.Description != string.Empty)
            {
                await services.assets.UpdateAsset(placeId, request.Description, assetInfo.name, assetInfo.genres.First(),
                    assetInfo.isCopyingAllowed, assetInfo.enableComments);
            }

            return new {};
        }
    }
}