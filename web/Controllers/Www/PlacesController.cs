using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/places")]
    [Host("www.caelus.lol")]
    public class PlacesController : ControllerBase
    {
        [HttpGet("{placeId}/settings")]
        public async Task<dynamic> GetPlaceSettings(long placeId)
        {
            var place = await services.assets.GetAssetCatalogInfo(placeId);
            return new
            {
                Creator = new
                {
                    Name = place.creatorName,
                    CreatorType = (int)place.creatorType,
                    CreatorTargetId = place.creatorTargetId,
                }
            };
        }
    }
}
