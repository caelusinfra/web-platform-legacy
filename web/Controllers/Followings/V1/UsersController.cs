using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Followings
{
    [ApiController]
    [Route("/v1/users")]
    [Host("followings.caelus.lol")]
    public class UsersControllerV1 : ControllerBase
    {
        [HttpGet("{userId:long}/universes/{universeId:long}/status")]
        public dynamic GetFollowingsStatus(long userId, long universeId)
        {
            return new
            {
                UniverseId = universeId,
                UserId = userId,
                CanFollow = true,
                IsFollowing = false,
                FollowingCountByType = 1,
                FollowingLimitByType = 200,
            };
        }
    }
}