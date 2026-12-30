using Microsoft.AspNetCore.Mvc;
using Aisaka.Models.Assets;
using Aisaka.Models.Db;
using Aisaka.WebCore.Exceptions;
using Aisaka.Services.Exceptions;


namespace Aisaka.Web.Controllers.Api
{
    [ApiController]
    [Route("/assets")]
    [Host("api.caelus.lol")]
    public class AssetsController : ControllerBase
    {   
        // these 2 may also need to be on develop
        [HttpGet("assets/{assetId}/versions")]
        public async Task<dynamic> GetAssetVersions(long assetId, string? cursor, int limit = 10, SortOrder sortOrder = SortOrder.Desc)
        {
            await services.assets.ValidatePermissions(assetId, safeUserSession.userId);
            if (limit is < 1 or > 100) limit = 10;
            int offset = !string.IsNullOrWhiteSpace(cursor) ? int.Parse(cursor) : 0;
            var versions = (await services.assets.GetAssetVersions(assetId, offset, limit, sortOrder)).ToList();
            return new
            {
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                nextPageCursor = versions.Count >= limit ? (offset + limit).ToString() : null,
                data = versions.Select(c => new
                {
                    Id = c.assetVersionId,
                    assetId = c.assetId,
                    assetVersionNumber = c.versionNumber,
                    creatorTargetId = c.creatorId,
                    creatingUniverseId = (string?)null,
                    created = c.createdAt,
                    isEqualToCurrentPublishedVersion = c.contentUrl == versions.First().contentUrl,
                    isPublished = true
                })
            };
        }

        [HttpGet("{assetId}/versions/{versionNumber}")]
        public async Task<dynamic> GetPublishedAssetVersion(long assetId, long versionNumber)
        {
            await services.assets.ValidatePermissions(assetId, safeUserSession.userId);
            var version = await services.assets.GetSpecificAssetVersion(assetId, versionNumber);
            var latestVersion = await services.assets.GetLatestAssetVersion(assetId);
            return new
            {
                Id = version.assetVersionId,
                version.assetId,
                assetVersionNumber = version.versionNumber,
                creatorTargetId = version.creatorId,
                creatorType = CreatorType.User,
                creatingUniverseId = (string?)null,
                created = version.createdAt,
                isEqualToCurrentPublishedVersion = version.contentUrl == latestVersion.contentUrl,
                isPublished = true,
            };
        }

        [HttpPost("award-badge")]
        public async Task<IActionResult> AwardBadgeLegacy(long userId = 0, long badgeId = 0)
        {
            if (!isRCC)
                throw new RobloxException(RobloxException.Forbidden, 0, "Unauthorized");

            if (userId == 0)
            {
                var q = Request.Query["userId"].FirstOrDefault();
                if (string.IsNullOrEmpty(q) || !long.TryParse(q, out userId) || userId <= 0)
                    throw new BadRequestException(0, "User does not exist.");
            }

            if (badgeId == 0)
            {
                var q = Request.Query["badgeId"].FirstOrDefault();
                if (string.IsNullOrEmpty(q) || !long.TryParse(q, out badgeId) || badgeId <= 0)
                    throw new BadRequestException(0, "Badge does not exist.");
            }

            var placeHeader = Request.Headers["Roblox-Place-Id"].FirstOrDefault()
                              ?? Request.Headers["roblox-place-id"].FirstOrDefault();
            if (string.IsNullOrEmpty(placeHeader) || !long.TryParse(placeHeader, out var placeId) || placeId <= 0)
                throw new BadRequestException(0, "Missing Roblox-Place-Id Header");

            await services.badges.AwardBadgeToUser(userId, badgeId, placeId);

            var user = await services.users.GetUserById(userId);
            var badgeProd = await services.assets.GetAssetCatalogInfo(badgeId);
            var msg = $"{user.username} won {badgeProd.creatorName}'s {badgeProd.name} award! :3";
            return Content(msg, "text/plain");
        }
    }
}