using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Games;
using Aisaka.WebCore.Exceptions;

namespace Aisaka.Web.Controllers.Badges
{
    [ApiController]
    [Route("/v1/badges")]
    [Host("badges.caelus.lol")]
    public class BadgesControllerV1 : ControllerBase
    {
        // NOTE: relative [HttpGet/Post/...] attributes are intentionally omitted on the actions in
        // this controller. The class-level [Route("/v1")] combined with a relative attribute resolves
        // to the same path as the absolute [Http*Bypass("/v1/...")] attribute below, which makes
        // ASP.NET MVC register two endpoints for one action and throw AmbiguousMatchException at
        // request time. The bypass attribute alone provides both the route (it extends
        // HttpMethodAttribute) and the BypassConfiguration registration (see RouterMiddleware).
        [HttpGet("{badgeId:long}")]
        [HttpPost("{badgeId:long}")]
        public async Task<BadgeAssetDetails> GetBadgeDetails(long badgeId)
        {
            var basic = await services.badges.GetBadgeInfo(badgeId);
            if (basic is null)
                throw new BadRequestException(0, "Badge is invalid or does not exist");

            var uni = (await services.games.MultiGetUniverseInfo(new[] { basic.universeId })).FirstOrDefault();
            if (uni == null)
                throw new BadRequestException(0, "Badge is invalid or does not exist");

            var extended = (await services.badges.GetBadgeInfoExtended(badgeId, uni, 1, 0, null)).ToList();
            if (extended.Count == 0)
                throw new BadRequestException(0, "Badge is invalid or does not exist");
            return extended[0];
        }

        [HttpPatch("{badgeId:long}")]
        public async Task<dynamic> UpdateBadgeConfig(long badgeId, [Required, FromBody] BadgeUpdateRequest request)
        {
            await services.assets.ValidatePermissions(badgeId, safeUserSession.userId);
            var basic = await services.badges.GetBadgeInfo(badgeId);
            if (basic is null)
                throw new BadRequestException(0, "Badge is invalid or does not exist");

            await services.badges.UpdateBadge(badgeId, request.enabled);
            await services.assets.UpdateAsset(badgeId);
            return new { };
        }


    }
}