using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Groups;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Models.Groups;

namespace Aisaka.Web.Controllers.Groups
{
    [ApiController]
    [Route("/v2/groups")]
    [Host("groups.caelus.lol")]
    public class WallControllerV2 : ControllerBase
    {
        private async Task CheckPermission(long groupId, GroupPermission permission)
        {
            if (userSession == null || !await services.groups.DoesUserHavePermission(userSession.userId, groupId, permission))
                throw new ForbiddenException();
        }

        [HttpGet("{groupId:long}/wall/posts")]
        public async Task<RobloxCollectionPaginated<WallEntryV2>> GetGroupWall(long groupId, int limit, string? cursor = null)
        {
            await CheckPermission(groupId, GroupPermission.ViewWall);
            int offset = int.Parse(cursor ?? "0");
            if (limit is > 100 or < 1) limit = 10;
            var result = (await services.groups.GetWall(groupId, limit, offset)).ToList();
            return new()
            {
                nextPageCursor = result.Count >= limit ? (limit + offset).ToString() : null,
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                data = result,
            };
        }
    }
}
