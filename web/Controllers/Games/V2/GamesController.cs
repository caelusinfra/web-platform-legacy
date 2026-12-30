using Microsoft.AspNetCore.Mvc;
using Aisaka.WebCore.Exceptions;
using Aisaka.Dto.Games;
using Aisaka.Models;

namespace Aisaka.Web.Controllers.Games
{
    [ApiController]
    [Route("/v2/games")]
    [Host("games.caelus.lol")]
    public class GamesControllerV2 : ControllerBase
    {
        // testing
        [HttpGet("{universeId}/media")]
        public async Task<RobloxCollection<GameMediaEntry>> GetGameMedia(long universeId)
        {
            var universe = (await services.games.MultiGetUniverseInfo(new[] { universeId })).First();
            if (universe == null)
            {
                throw new BadRequestException(0, "Universe doesn't exist");
            }
            var result = await services.games.GetGameMedia(universe.rootPlaceId);
            return new()
            {
                data = result,
            };
        }
    }
}