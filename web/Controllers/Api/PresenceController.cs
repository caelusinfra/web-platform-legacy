using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Games;

namespace Aisaka.Web.Controllers.Api
{
    [ApiController]
    [Route("/presence")]
    [Host("api.caelus.lol")]
    public class PresenceController : ControllerBase
    {
        [HttpPost("register-game-presence")]
        public async Task<dynamic> RegisterGamePresence(long visitorId, long placeId, Guid gameId, string locationType)
        {
            if (!isServer)
                throw new Aisaka.WebCore.Exceptions.UnauthorizedException(0, "Unauthorized");

            switch (locationType)
            {
                case "Game":
                    await services.gameServer.OnPlayerJoin(visitorId, placeId, gameId.ToString());
                    break;
                default:
                    break;
            }

            return Ok();
        }

        [HttpPost("register-absence")]
        public async Task RegisterGamePresenceAbsence(long visitorId)
        {
            if (!isServer)
                throw new UnauthorizedAccessException();
            var gameServers = (List<GameServerEntry>)await services.gameServer.GetGamesUserIsPlaying(visitorId);
            GameServerEntry gameServerEntry = gameServers.FirstOrDefault();

            await services.gameServer.OnPlayerLeave(visitorId, gameServerEntry.assetId, gameServerEntry.id);
        }
    }
}