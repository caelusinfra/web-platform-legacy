using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Groups;
using Aisaka.Models;

namespace Aisaka.Web.Controllers.Groups
{
    [ApiController]
    [Route("/v2/users")]
    [Host("groups.caelus.lol")]
    public class UsersControllerV2 : ControllerBase
    {
        [HttpGet("{userId:long}/groups/roles")]
        public async Task<RobloxCollection<dynamic>> GetUserGroupsAndRoles(long userId)
        {
            var roles = (await services.groups.GetAllRolesForUser(userId)).ToList();
            var groups = (await services.groups.MultiGetGroupsById(roles.Select(r => r.groupId)))
                .ToDictionary(g => g.id);
            var result = new List<dynamic>();
            foreach (var role in roles)
            {
                if (!groups.TryGetValue(role.groupId, out var groupDetails))
                    continue;
                result.Add(new
                {
                    group = new
                    {
                        id = groupDetails.id,
                        name = groupDetails.name,
                        memberCount = groupDetails.memberCount,
                    },
                    role = role,
                });
            }

            RoleWithPermissions AdministrationRole = await services.groups.GetUserRoleInGroup(1, userId);
            if ((AdministrationRole.name == "Staff" && AdministrationRole.rank >= 254) || (AdministrationRole.name == "Administrator" && AdministrationRole.rank >= 255))
            {
                result.Add(new
                {
                    group = new { id = 1200769, name = "Aisaka Admin", memberCount = 100 },
                    role = new { id = 41221804, name = "Admin", rank = 100 }
                });
            }

            if (AdministrationRole.name == "Contributors" && AdministrationRole.rank == 253)
            {
                result.Add(new
                {
                    group = new { id = 2868472, name = "Aisaka Interns", memberCount = 100 },
                    role = new { id = 19734284, name = "Intern", rank = 110 }
                });
            }

            if (AdministrationRole.name == "Star Creators" && AdministrationRole.rank == 252)
            {
                result.Add(new
                {
                    group = new { id = 4199740, name = "Roblox Video Stars", memberCount = 1000 },
                    role = new { id = 28395549, name = "Video Star", rank = 100 }
                });
            }

            return new() { data = result };
        }
    }
}
