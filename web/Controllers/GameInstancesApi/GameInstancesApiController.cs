using Microsoft.AspNetCore.Mvc;
using Aisaka.WebCore.Attributes;
namespace Aisaka.Web.Controllers.GameInstancesApi
{
    [ApiController]
    [Route("/")]
    [Host("gameinstances-api.caelus.lol")]
    public class GameInstancesApiController : ControllerBase
    {
        // Where do you go?
        [RequireRccRequest]
        [HttpPost("v2/CreateOrUpdate")]
        [HttpPost("v1/CreateOrUpdate")]
        public async Task<ActionResult> GetOrCreate([FromQuery] Guid gameId)
        {
            var gameServer = await services.gameServer.GetGameServer(gameId);
            if (gameServer == null)
                return NotFound();

            await services.gameServer.SetServerPing(gameId.ToString());
            await services.gameServer.SetServerStatus(gameId);
            return Ok();
        }

        [RequireRccRequest]
        [HttpPost("v2/Close")]
        [HttpPost("v1/Close")]
        public async Task<ActionResult> CloseInstance(Guid gameId)
        {
            var gameServer = await services.gameServer.GetGameServer(gameId);
            if (gameServer == null)
                return Ok();

           await services.gameServer.DeleteGameServer(gameId.ToString());
           return Ok();
        }
    }
}