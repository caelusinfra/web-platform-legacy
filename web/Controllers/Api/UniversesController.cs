using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Api
{
    [ApiController]
    [Route("/universes")]
    [Host("api.caelus.lol")]
    public class UniversesController : ControllerBase
    {
        [HttpGet("{universeId:long}/cloudeditenabled")]
        public async Task<dynamic> IsCloudEditEnabled(long universeId)
        {
            // TODO: implement cloudedit
            return new
            {
                enabled = false
            };
        }

        [HttpGet("validate-place-join"), HttpPost("validate-place-join")]
        public async Task<string> ValidateJoin(long originPlaceId, long destinationPlaceId)
        {
            //TODO: make this actually do something?
            return "true";
        }

        [HttpGet("get-universe-containing-place")]
        public async Task<dynamic> GetUniverse(long placeid)
        {
            return new
            {
                UniverseId = await services.games.GetUniverseId(placeid)
            };
        }
    }
}