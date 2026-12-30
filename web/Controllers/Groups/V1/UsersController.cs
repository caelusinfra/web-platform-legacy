using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.WebCore.Exceptions;
using Aisaka.Logging;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.WebsiteModels.Groups;

namespace Aisaka.Web.Controllers.Groups
{
    [ApiController]
    [Route("/v1")]
    [Host("groups.caelus.lol")]
    public class UsersControllerV1 : ControllerBase
    {
        private void FeatureCheck() => FeatureFlags.FeatureCheck(FeatureFlag.GroupsEnabled);

        [HttpGet("users/{userId:long}/groups/roles")]
        public async Task<dynamic> GetUserGroupsWithRoles(long userId)
        {
            FeatureCheck();
            var roles = (await services.groups.GetAllRolesForUser(userId)).ToList();
            var groups = (await services.groups.MultiGetGroupsById(roles.Select(r => r.groupId)))
                .ToDictionary(g => g.id);
            var result = new List<dynamic>();
            foreach (var role in roles)
            {
                if (!groups.TryGetValue(role.groupId, out var groupData))
                    continue;
                result.Add(new
                {
                    role = role,
                    group = groupData,
                });
            }
            return new { data = result };
        }

        [HttpGet("users/{userId:long}/groups/primary/role")]
        public async Task<dynamic?> GetPrimaryGroup(long userId)
        {
            FeatureCheck();
            var result = await services.groups.GetPrimaryGroupId(userId);
            if (result != null)
            {
                Writer.Info(LogGroup.Group, "User primary group is {0}", result);
                var details = (await services.groups.GetAllRolesForUser(userId)).ToList().Find(a => a.groupId == result);
                if (details == null) return null;
                var groupData = await services.groups.GetGroupById(details.groupId);
                return new
                {
                    role = details,
                    group = groupData,
                };
            }
            return null;
        }

        [HttpPost("user/groups/primary")]
        public async Task SetPrimaryGroup([Required, FromBody] SetPrimaryGroupRequest request)
        {
            FeatureCheck();
            var role = await services.groups.GetUserRoleInGroup(request.groupId, safeUserSession.userId);
            if (role.rank == 0)
                throw new BadRequestException(2, "You aren't a member of the group specified");
            await services.groups.SetPrimaryGroupId(request.groupId, safeUserSession.userId);
        }

        [HttpDelete("user/groups/primary")]
        public async Task DeletePrimaryGroup()
        {
            FeatureCheck();
            await services.groups.DeletePrimaryGroupId(safeUserSession.userId);
        }
    }
}
