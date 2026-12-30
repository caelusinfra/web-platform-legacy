using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Friends;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Services.App.FeatureFlags;

namespace Aisaka.Web.Controllers.Friends
{
    [ApiController]
    [Route("/v1")]
    [Host("friends.caelus.lol")]
    public class UsersControllerV1 : ControllerBase
    {
        [HttpGet("users/{userId:long}/friends/statuses")]
        public async Task<dynamic> MultiGetFriendshipStatus([FromQuery] string userIds)
        {
            if (string.IsNullOrWhiteSpace(userIds))
                throw new BadRequestException();

            var tokens = userIds.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            );

            if (tokens.Length == 0)
                throw new BadRequestException();

            var ids = new HashSet<long>();
            foreach (var token in tokens)
            {
                if (!long.TryParse(token, out var id))
                    throw new BadRequestException();

                ids.Add(id);
            }

            if (ids.Count == 0 || ids.Count > 100)
                throw new BadRequestException();

            var data = await services.friends.MultiGetFriendshipStatus(safeUserSession.userId, ids.ToList());
            return new
            {
                data = data,
            };
        }

        [HttpGet("users/{userId:long}/friends")]
        public async Task<RobloxCollection<FriendEntry>> GetUserFriends(long userId)
        {
            var result = await services.friends.GetFriends(userId);
            return new RobloxCollection<FriendEntry>()
            {
                data = result,
            };
        }

        [HttpPost("users/{userIdToRequest}/request-friendship")]
        public async Task<dynamic> RequestFriendship(long userIdToRequest)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.FriendingEnabled);
            if (!await services.cooldown.TryIncrementBucketCooldown($"RequestFriendship:{safeUserSession.userId}", 5, TimeSpan.FromMinutes(5)))
                return StatusCode(429);
            if (safeUserSession.userId == userIdToRequest)
                throw new BadRequestException(7, "The user cannot be friends with itself");
            await services.friends.RequestFriendship(safeUserSession.userId, userIdToRequest);

            return new
            {
                success = true,
                isCaptchaRequired = false,
            };
        }

        [HttpPost("users/{userIdToAccept:long}/accept-friend-request")]
        public async Task AcceptFriendRequest(long userIdToAccept)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.FriendingEnabled);
            if (safeUserSession.userId == userIdToAccept)
                throw new BadRequestException(7, "The user cannot be friends with itself");

            await services.friends.AcceptFriendRequest(safeUserSession.userId, userIdToAccept);
        }

        [HttpPost("users/{userIdToDecline:long}/decline-friend-request")]
        public async Task DeclineFriendRequest(long userIdToDecline)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.FriendingEnabled);
            await services.friends.DeclineFriendRequest(safeUserSession.userId, userIdToDecline);
        }

        [HttpPost("users/{userIdToRemove:long}/unfriend")]
        public async Task<IActionResult> UnfriendUser(long userIdToRemove)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.FriendingEnabled);
            if (!await services.cooldown.TryIncrementBucketCooldown($"UnfriendUser:{safeUserSession.userId}", 5, TimeSpan.FromMinutes(5)))
                return StatusCode(429);
            await services.friends.DeleteFriend(safeUserSession.userId, userIdToRemove);
            return Ok();
        }

        [HttpPost("users/{userIdToFollow:long}/follow")]
        public async Task<dynamic> FollowUser(long userIdToFollow)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.FollowingEnabled);
            if (!await services.cooldown.TryIncrementBucketCooldown($"FollowUser:{safeUserSession.userId}", 5, TimeSpan.FromMinutes(5)))
                return StatusCode(429);
            if (userIdToFollow == safeUserSession.userId)
                throw new BadRequestException();
            await services.friends.FollowerUser(safeUserSession.userId, userIdToFollow);

            return new
            {
                success = true,
                isCaptchaRequired = false,
            };
        }

        [HttpPost("users/{userIdToUnfollow:long}/unfollow")]
        public async Task<IActionResult> DeleteFollowing(long userIdToUnfollow)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.FollowingEnabled);
            if (!await services.cooldown.TryIncrementBucketCooldown($"UnfollowUser:{safeUserSession.userId}", 5, TimeSpan.FromMinutes(5)))
                return StatusCode(429);
            await services.friends.DeleteFollowing(safeUserSession.userId, userIdToUnfollow);
            return Ok();
        }

        [HttpGet("users/{userId:long}/followers/count")]
        public async Task<dynamic> CountFollowers(long userId)
        {
            var result = await services.friends.CountFollowers(userId);
            return new
            {
                count = result,
            };
        }

        [HttpGet("users/{userId:long}/followings/count")]
        public async Task<dynamic> CountFollowings(long userId)
        {
            var result = await services.friends.CountFollowings(userId);
            return new
            {
                count = result,
            };
        }

        [HttpGet("users/{userId:long}/friends/count")]
        public async Task<dynamic> CountFriends(long userId)
        {
            var result = await services.friends.CountFriends(userId);
            return new
            {
                count = result,
            };
        }

        [HttpGet("users/{userId:long}/followers")]
        public async Task<RobloxCollectionPaginated<FriendEntry>> GetFollowers(long userId, int limit, string? cursor)
        {
            if (limit is > 100 or < 1) limit = 10;
            return await services.friends.GetFollowers(userId, cursor, limit);
        }

        [HttpGet("users/{userId:long}/followings")]
        public async Task<RobloxCollectionPaginated<FriendEntry>> GetFollowings(long userId, int limit, string? cursor)
        {
            if (limit is > 100 or < 1) limit = 10;
            return await services.friends.GetFollowings(userId, cursor, limit);
        }

        [HttpGet("user/friend-requests/count")]
        public async Task<dynamic> GetFriendRequestCount()
        {
            var result = await services.friends.GetFriendRequestCount(safeUserSession.userId);
            return new
            {
                count = result,
            };
        }

        [HttpPost("user/following-exists")]
        public async Task<dynamic> FollowingExists([Required, FromBody] FollowingExistsRequest request)
        {
            var targets = (request.targetUserIds ?? Enumerable.Empty<long>()).Distinct().ToList();
            if (targets.Count > 200)
                throw new BadRequestException();

            var followingSet = userSession is null
                ? new HashSet<long>()
                : await services.friends.MultiGetFollowing(userSession.userId, targets);

            var result = new List<dynamic>();
            foreach (var userId in targets)
            {
                result.Add(new
                {
                    isFollowing = followingSet.Contains(userId),
                    userId,
                });
            }

            return new
            {
                followings = result,
            };
        }
    }
}