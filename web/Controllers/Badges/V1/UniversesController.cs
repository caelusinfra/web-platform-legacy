using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Games;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Models.Db;

namespace Aisaka.Web.Controllers.Badges
{
    [ApiController]
    [Route("/v1/universes")]
    [Host("badges.caelus.lol")]
    public class UniversesControllerV1 : ControllerBase
    {
       [HttpGet("{universeId:long}/badges")]
        public async Task<RobloxCollectionPaginated<BadgeAssetDetails>> GetUniverseBadges(long universeId,
            int limit = 10, string? cursor = null, SortOrder? sortOrder = SortOrder.Asc)
        {
            if (limit is > 100 or < 1) limit = 10;
            var offset = cursor != null ? int.Parse(cursor) : 0;
            var uni = (await services.games.MultiGetUniverseInfo(new[] { universeId })).FirstOrDefault();
            if (uni == null)
                throw new BadRequestException(0, "Badge is invalid or does not exist");

            var badgeInfo = (await services.badges.GetBadgesForUniverse(uni, limit, offset, sortOrder)).ToList();

            return new RobloxCollectionPaginated<BadgeAssetDetails>
            {
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                nextPageCursor = badgeInfo.Count >= limit ? (offset + limit).ToString() : null,
                data = badgeInfo,
            };
        }
    }
}