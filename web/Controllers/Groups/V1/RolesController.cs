using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Groups;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Models.Groups;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.WebsiteModels.Groups;
using BadRequestException = Aisaka.WebCore.Exceptions.BadRequestException;

namespace Aisaka.Web.Controllers.Groups
{
    [ApiController]
    [Route("/v1/groups")]
    [Host("groups.caelus.lol")]
    public class RolesControllerV1 : ControllerBase
    {
        private void FeatureCheck() => FeatureFlags.FeatureCheck(FeatureFlag.GroupsEnabled);

        private async Task CheckPermission(long groupId, GroupPermission permission)
        {
            if (userSession == null || !await services.groups.DoesUserHavePermission(userSession.userId, groupId, permission))
                throw new ForbiddenException();
        }

        [HttpGet("{groupId:long}/roles")]
        public async Task<dynamic> GetGroupRoles(long groupId)
        {
            FeatureCheck();
            var roles = (await services.groups.GetRolesInGroup(groupId)).ToList();
            roles.Sort((a, b) => a.rank > b.rank ? 1 : a.rank == b.rank ? 0 : -1);
            return new
            {
                groupId = groupId,
                roles = roles,
            };
        }

        [HttpGet("{groupId:long}/roles/{roleSetId:long}/users")]
        public async Task<RobloxCollectionPaginated<GroupUserWithRoleId>> GetGroupMembersByRoleSet(long groupId, long roleSetId, int limit = 10, string? sortOrder = "asc", string? cursor = null, string? username = null)
        {
            FeatureCheck();
            var offset = int.Parse(cursor ?? "0");
            if (limit is > 100 or < 0) limit = 10;
            if (sortOrder != "asc" && sortOrder != "desc") sortOrder = "asc";
            var members = (await services.groups.GetGroupMembersByRoleSet(groupId, roleSetId, limit, offset, sortOrder, username)).Select(c => new GroupUserWithRoleId()
            {
                userId = c.user.userId,
                username = c.user.username,
                displayName = c.user.displayName,
                roleId = c.role.id,
            }).ToList();
            return new()
            {
                nextPageCursor = members.Count >= limit ? (members.Count + offset).ToString() : null,
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                data = members,
            };
        }

        [HttpGet("{groupId:long}/roles/permissions")]
        public async Task<RobloxCollection<GroupPermissionsEntryApi>> GetRolesWithPermissions(long groupId)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.ChangeRank);
            var result = await services.groups.GetRolesInGroupWithPermissions(groupId);
            return new()
            {
                data = result.Select(c => new GroupPermissionsEntryApi(c)),
            };
        }

        [HttpGet("{groupId:long}/roles/{roleSetId}/permissions")]
        public async Task<GroupPermissionsEntryApi> GetRolePermissions(long groupId, long roleSetId)
        {
            FeatureCheck();
            var value = (await services.groups.GetRolesInGroupWithPermissions(groupId)).First(a => a.id == roleSetId);
            return new GroupPermissionsEntryApi(value);
        }

        [HttpPatch("{groupId:long}/roles/{roleSetId:long}/permissions")]
        public async Task UpdatePermissions(long groupId, long roleSetId, [Required, FromBody] UpdatePermissionsRequest permissions)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            await services.groups.UpdateRolePermissions(groupId, roleSetId, permissions.permissions, safeUserSession.userId);
        }

        [HttpPost("{groupId:long}/rolesets/create")]
        public async Task<RoleEntry> CreateRoleSet(long groupId, [Required, FromBody] CreateRoleRequest request)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            var bal = await services.economy.GetUserRobux(safeUserSession.userId);
            if (bal < 25)
                throw new BadRequestException(3, "You do not have enough funds to purchase this role");
            try
            {
                return await services.groups.CreateRoleSet(groupId, request.name, request.description, request.rank, safeUserSession.userId);
            }
            catch (ArgumentException e)
            {
                throw new BadRequestException(0, e.Message);
            }
        }

        [HttpPatch("{groupId:long}/rolesets/{roleSetId:long}")]
        public async Task UpdateRoleSet(long groupId, long roleSetId, [Required, FromBody] CreateRoleRequest request)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            try
            {
                await services.groups.UpdateRoleSet(groupId, roleSetId, request.name, request.description, request.rank, safeUserSession.userId);
            }
            catch (ArgumentException e)
            {
                throw new BadRequestException(0, e.Message);
            }
        }

        [HttpDelete("{groupId:long}/rolesets/{roleSetId:long}")]
        public async Task DeleteRoleSet(long groupId, long roleSetId)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            await services.groups.DeleteRole(groupId, roleSetId, safeUserSession.userId);
        }
    }
}
