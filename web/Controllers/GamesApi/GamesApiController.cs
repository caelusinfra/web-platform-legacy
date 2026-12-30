using Microsoft.AspNetCore.Mvc;
using Aisaka.WebCore.Exceptions;
using Aisaka.WebCore.Attributes;
namespace Aisaka.Web.Controllers.GamesApi
{
    [ApiController]
    [Route("/")]
    [Host("games-api.caelus.lol")]
    public class GamesApiController : ControllerBase
    {
        [RequireRccRequest]
        [HttpPost("v1.0/Refresh")]
        [HttpPost("v2.0/Refresh")]
        public async Task<ActionResult> RefreshGameInstance(Guid gameId, long clientCount, Decimal gameTime)
        {
            var gameServer = await services.gameServer.GetGameServer(gameId);
            if (gameServer == null)
                return NotFound();

            if (clientCount == 0 && gameTime > 120)
            {
                await services.gameServer.ShutDownServer(gameId.ToString());
                return Ok();
            }

            
            await services.gameServer.SetServerPing(gameId.ToString());
            return Ok();
        }
    }
}