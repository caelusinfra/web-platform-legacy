using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Friends;
using Aisaka.Models;

namespace Aisaka.Web.Controllers.Friends
{
    [ApiController]
    [Route("/v1")]
    [Host("friends.caelus.lol")]
    public class FriendsControllerV1 : ControllerBase
    {
        [HttpGet("metadata")]
        public dynamic GetMetadata()
        {
            return new
            {
                isNearbyUpsellEnabled = false,
                isFriendsUserDataStoreCacheEnabled = false,
                userName = safeUserSession.username,
                displayName = safeUserSession.username,
            };
        }

        [HttpGet("my/friends/requests")]
        public async Task<RobloxCollectionPaginated<FriendEntry>> GetMyFriendRequests(string? cursor, int limit)
        {
            if (limit is <= 0 or > 100) limit = 10;

            return await services.friends.GetFriendRequests(safeUserSession.userId, cursor, limit);
        }
    }
}