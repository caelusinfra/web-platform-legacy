using Aisaka.Models.Assets;
using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/ide")]
    [Host("www.caelus.lol")]
    public class IdeController : ControllerBase
    {
        [HttpPost("places/createV2")]
        public async Task<dynamic> CreatePlace([FromQuery] long universeId, [FromQuery] long templatePlaceIdToUse = 0)
        {
            await services.games.CanManageUniverse(safeUserSession.userId, universeId);

            var asset = await services.assets.CreatePlace(safeUserSession.userId, CreatorType.User, safeUserSession.userId);
            await services.games.AddPlaceInUniverse(universeId, asset.placeId);

            return Ok(new
            {
                PlaceId = asset.placeId,
            });
        }
    }
}
