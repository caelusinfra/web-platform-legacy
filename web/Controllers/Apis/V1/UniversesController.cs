using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Apis
{
    [ApiController]
    [Route("/universes/v1")]
    [Host("apis.caelus.lol")]
    public class UniversesControllerV1 : ControllerBase
    {
        [HttpGet("places/{placeId}/universe")]
        public async Task<dynamic> GetUniverseForPlace(long placeId)
        {
            long universeId;
            try
            {
                universeId = await services.games.GetUniverseId(placeId);
            }
            catch
            {
                return NotFound(new { errors = new[] { new { code = 0, message = "Place not found" } } });
            }

            return new { universeId };
        }
    }
}