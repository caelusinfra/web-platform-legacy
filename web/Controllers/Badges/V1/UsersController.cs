using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Games;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Models.Db;
using Aisaka.Services.Exceptions;

namespace Aisaka.Web.Controllers.Badges
{
    [ApiController]
    [Route("/v1/users")]
    [Host("badges.caelus.lol")]
    public class UsersControllerV1 : ControllerBase
    {
        private static long RequirePlaceId(HttpRequest request, long? placeId)
        {
            if (placeId is > 0)
                return placeId.Value;
            var h = request.Headers["Roblox-Place-Id"].FirstOrDefault()
                    ?? request.Headers["roblox-place-id"].FirstOrDefault();
            if (string.IsNullOrEmpty(h) || !long.TryParse(h, out var pid) || pid <= 0)
                throw new BadRequestException(0, "Missing Roblox-Place-Id Header");
            return pid;
        }

        private static (long userId, long badgeId) ResolveAwardIds(HttpRequest request, long userId, long badgeId)
        {
            if (userId == 0)
            {
                var q = request.Query["userId"].FirstOrDefault();
                if (string.IsNullOrEmpty(q) || !long.TryParse(q, out userId) || userId <= 0)
                    throw new BadRequestException(0, "User does not exist.");
            }

            if (badgeId == 0)
            {
                var q = request.Query["badgeId"].FirstOrDefault();
                if (string.IsNullOrEmpty(q) || !long.TryParse(q, out badgeId) || badgeId <= 0)
                    throw new BadRequestException(0, "Badge does not exist.");
            }

            return (userId, badgeId);
        }

        [HttpGet("{userId:long}/badges")]
        public async Task<RobloxCollectionPaginated<BadgeAssetDetails>> GetBadges(long userId, int limit = 10,
            string? cursor = null, SortOrder? sortOrder = SortOrder.Asc)
        {
            if (limit is > 100 or < 1) limit = 10;
            var offset = cursor != null ? int.Parse(cursor) : 0;
            var badgeInfo = (await services.badges.GetBadgesForUser(userId, limit, offset, sortOrder)).ToList();

            return new RobloxCollectionPaginated<BadgeAssetDetails>
            {
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                nextPageCursor = badgeInfo.Count >= limit ? (offset + limit).ToString() : null,
                data = badgeInfo,
            };
        }

        [HttpGet("{userId:long}/badges/awarded-dates")]
        public async Task<dynamic> GetBadgeTimestamps(long userId, [Required] string badgeIds)
        {
            var ids = badgeIds.Split(",").Select(long.Parse).ToArray();
            if (ids.Length == 0)
                return new { data = Array.Empty<BadgeAwardDate>() };
            return new
            {
                data = await services.badges.GetUserBadgeAwardedDates(userId, ids),
            };
        }

        [HttpPost("{userId:long}/badges/{badgeId:long}/award-badge")]
        public async Task<dynamic> AwardBadge(long userId, long badgeId, long? placeId)
        {
            if (!isRCC)
                throw new RobloxException(RobloxException.Forbidden, 0, "Unauthorized");

            (userId, badgeId) = ResolveAwardIds(Request, userId, badgeId);
            var pid = RequirePlaceId(Request, placeId);

            await services.badges.AwardBadgeToUser(userId, badgeId, pid);

            var universeId = await services.games.GetUniverseId(pid);
            var uniInfo = (await services.games.MultiGetUniverseInfo(new[] { universeId })).First();
            return new
            {
                creatorType = uniInfo.creator.type,
                creatorId = uniInfo.creator.id,
                awardAssetIds = Array.Empty<dynamic>(),
            };
        }

        [HttpDelete("{userId:long}/badges/{badgeId:long}")]
        public async Task<dynamic> RemoveBadgeFromUser(long userId, long badgeId)
        {
            if (!isRCC)
                throw new RobloxException(RobloxException.Forbidden, 0, "Unauthorized");

            await services.users.GetUserById(userId);
            if (await services.badges.GetBadgeInfo(badgeId) is null)
                throw new BadRequestException(0, "Badge is invalid or does not exist");

            await services.users.DeleteUserAsset(userId, badgeId);
            return new { };
        }
    }
}