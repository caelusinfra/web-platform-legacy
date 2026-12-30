using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Groups;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models.Groups;
using Aisaka.Models.Staff;
using Aisaka.Services;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.WebsiteModels.Groups;

namespace Aisaka.Web.Controllers.Groups
{
    [ApiController]
    [Route("/v1/groups")]
    [Host("groups.caelus.lol")]
    public class WallControllerV1 : ControllerBase
    {
        private void FeatureCheck() => FeatureFlags.FeatureCheck(FeatureFlag.GroupsEnabled);

        private async Task CheckPermission(long groupId, GroupPermission permission)
        {
            if (userSession == null || !await services.groups.DoesUserHavePermission(userSession.userId, groupId, permission))
                throw new ForbiddenException();
        }

        [HttpPost("{groupId:long}/wall/posts")]
        public async Task<WallEntry> PostToWall(long groupId, [Required, FromBody] CreateWallPostRequest request)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.PostToWall);
            try
            {
                var post = await services.groups.CreateWallPost(groupId, safeUserSession.userId, request.body);
                post.poster.username = safeUserSession.username;
                return post;
            }
            catch (CooldownException)
            {
                throw new TooManyRequestsException(4, "You are posting too fast, please try again in a few minutes.");
            }
        }

        [HttpDelete("{groupId:long}/wall/posts/{postId:long}")]
        public async Task DeleteGroupWallPost(long groupId, long postId)
        {
            FeatureCheck();
            var data = await services.groups.GetWallPostById(groupId, postId);
            if (userSession != null && data.poster.userId != userSession.userId)
            {
                var isModerator = (await services.users.GetStaffPermissions(userSession.userId))
                    .Any(a => a.permission == Access.DeleteGroupWallPost);

                if (!isModerator)
                {
                    ; // confirm has permission
                    await CheckPermission(groupId, GroupPermission.DeleteFromWall);
                }
            }

            if (userSession == null)
                throw new UnauthorizedException();

            await services.groups.DeleteWallPostById(groupId, postId, userSession.userId);
        }
    }
}
