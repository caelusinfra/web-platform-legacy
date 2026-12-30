using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Games;
using Aisaka.Models;
using Aisaka.Models.Assets;

namespace Aisaka.Web.Controllers.Games
{
    [ApiController]
    [Route("/v2/groups")]
    [Host("games.caelus.lol")]
    public class GroupsControllerV2 : ControllerBase
    {
        [HttpGet("{groupId:long}/games")]
        public async Task<RobloxCollectionPaginated<GamesForCreatorEntry>> GetGroupGames(long groupId,
            [FromQuery] string? sortOrder, [FromQuery] string? accessFilter, [FromQuery] int limit = 10, [FromQuery] string? cursor = null)
        {
            if (limit is > 100 or < 1) limit = 10;
            int offset = int.Parse(cursor ?? "0");
            var result =
                (await services.games.GetGamesForType(CreatorType.Group, groupId, limit, offset, sortOrder ?? "asc", accessFilter ?? "All")).ToList();
            return new RobloxCollectionPaginated<GamesForCreatorEntry>()
            {
                nextPageCursor = result.Count >= limit ? (offset + limit).ToString() : null,
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                data = result,
            };
        }
    }
}