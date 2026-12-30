using System.ComponentModel.DataAnnotations;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Groups;
using Aisaka.Dto.Users;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Models.Groups;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services.Exceptions;
using Aisaka.Web.WebsiteModels.Groups;
using BadRequestException = Aisaka.WebCore.Exceptions.BadRequestException;
using StatusEntry = Aisaka.Dto.Groups.StatusEntry;

namespace Aisaka.Web.Controllers.Groups
{
    [ApiController()]
    [Route("/v1/groups")]
    [Host("groups.caelus.lol")]
    public class GroupsControllerV1 : ControllerBase
    {
        private void FeatureCheck() => FeatureFlags.FeatureCheck(FeatureFlag.GroupsEnabled);

        private async Task CheckPermission(long groupId, GroupPermission permission)
        {
            if (userSession == null || !await services.groups.DoesUserHavePermission(userSession.userId, groupId, permission))
                throw new ForbiddenException();
        }

        [HttpGet("configuration/metadata")]
        public dynamic GetMetadata()
        {
            FeatureCheck();
            return new
            {
                groupConfiguration = new
                {
                    nameMaxLength = 50,
                    descriptionMaxLength = 1000,
                    iconMaxFileSizeMb = 2,
                    cost = 100,
                },
                recurringPayoutsConfiguration = new
                {
                    maxPayoutPartners = 20,
                },
                roleConfiguration = new
                {
                    nameMaxLength = 100,
                    descriptionMaxLength = 1000,
                    limit = 40,
                    cost = 25,
                    minRank = 0,
                    maxRank = 255,
                },
                isPrmeiumPayoutsEnabled = true,
                isDefaultEmblemPolicyEnabled = true,
            };
        }

        [HttpGet("search/metadata")]
        public dynamic GetGroupsSearchMetadata()
        {
            //TODO: remove? seems pretty useless to us
            FeatureCheck();
            return new
            {
                SuggestedGroupKeywords = new List<string>()
                {
                    "Game Studios",
                    "Military",
                    "Roleplaying",
                    "Fan",
                },
            };
        }

        [HttpGet("search")]
        [HttpGet("search/lookup")]
        public async Task<dynamic> SearchGroups(string keyword, string? cursor, int limit = 10,
            bool prioritizeExactMatch = false)
        {
            FeatureCheck();
            var offset = int.Parse(cursor ?? "0");
            var result = (await services.groups.SearchGroups(keyword, cursor, limit)).ToList();
            return new
            {
                keyword = keyword,
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                nextPageCursor = result.Count >= limit ? (result.Count + offset).ToString() : null,
                data = result,
            };
        }

        [HttpGet("metadata")]
        public async Task<dynamic> GetGroupMetadata()
        {
            FeatureCheck();
            var groupCount = 0;
            if (userSession != null)
            {
                groupCount = await services.groups.CountUserGroups(userSession.userId);
            }

            return new
            {
                groupLimit = 100,
                currentGroupCount = groupCount,
                groupStatusMaxLength = 255,
                groupPostMaxLength = 500,
                isGroupWallNotificationsEnabled = false,
                groupWallNotificationsSubscribeIntervalInMilliseconds = 60 * 1000,
                areProfileGroupsHidden = false,
                isGroupDetailsPolicyEnabled = true,
            };
        }

        [HttpPost("{groupId:long}/claim-ownership")]
        public async Task ClaimGroup(long groupId)
        {
            FeatureCheck();
            var details = await services.groups.GetGroupById(groupId);
            if (details.owner != null)
                throw new ForbiddenException(12, "This group already has an owner");
            if (details.isLocked)
                throw new BadRequestException(1, "The group is invalid or does not exist");
            var role = await services.groups.GetUserRoleInGroup(groupId, safeUserSession.userId);
            if (role.rank == 0)
                throw new BadRequestException(11, "You are not authorized to claim this group");
            await services.groups.ClaimGroup(groupId, safeUserSession.userId);
        }

        [HttpGet("{groupId:long}/users")]
        public async Task<RobloxCollectionPaginated<GroupMemberEntry>> GetGroupMembers(long groupId, int limit = 10, string sortOrder = "asc", string? cursor = null, string? username = null)
        {
            FeatureCheck();
            int offset = int.Parse(cursor ?? "0");
            if (limit is > 100 or < 0) limit = 10;
            if (sortOrder != "asc" && sortOrder != "desc") sortOrder = "asc";
            var members = (await services.groups.GetGroupMembers(groupId, limit, offset, sortOrder, username)).ToList();
            return new()
            {
                nextPageCursor = members.Count >= limit ? (members.Count + offset).ToString() : null,
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                data = members,
            };
        }

        [HttpPost("{groupId:long}/users")]
        public async Task JoinGroup(long groupId)
        {
            FeatureCheck();
            await services.groups.JoinGroup(groupId, safeUserSession.userId);
        }

        [HttpDelete("{groupId:long}/users/{userId:long}")]
        public async Task RemoveUserFromGroup(long groupId, long userId)
        {
            FeatureCheck();
            // TODO: Consider adding a floodcheck. Right now, it's too easy for someone to just kick every member of a group (e.g. if a big group owner got compromised).
            if (userId != safeUserSession.userId)
            {
                await CheckPermission(groupId, GroupPermission.RemoveMembers);
            }
            await services.groups.RemoveUserFromGroup(groupId, userId, safeUserSession.userId);
        }

        [HttpPatch("{groupId:long}/users/{userId:long}")]
        public async Task UpdateUserRole(long groupId, long userId, [Required, FromBody] SetRoleRequest request)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.ChangeRank);
            if (safeUserSession.userId == userId)
                throw new BadRequestException(23, "You cannot change your own role");

            try
            {
                await services.groups.SetUserRole(groupId, userId, request.roleId, safeUserSession.userId);
            }
            catch (ArgumentException e)
            {
                throw new BadRequestException(0, e.Message);
            }
        }

        [HttpPatch("{groupId:long}/status")]
        public async Task<StatusEntry> UpdateGroupStatus(long groupId, [Required, FromBody] UpdateStatusRequest request)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.PostToStatus);
            try
            {
                var result = await services.groups.SetGroupStatus(groupId, safeUserSession.userId, request.message);
                result.poster.username = safeUserSession.username;
                return result;
            }
            catch (FloodcheckException)
            {
                throw new TooManyRequestsException(0, "Too many requests. Try again in a few minutes");
            }
        }

        [HttpGet("{groupId:long}/relationships/{relationshipType}")]
        public async Task<dynamic> GetGroupRelationships(long groupId, RelationshipType relationshipType, int maxRows, int startRowIndex)
        {
            FeatureCheck();
            if (maxRows is > 100 or < 0) maxRows = 10;
            return new
            {
                groupId = groupId,
                relationshipType = relationshipType.ToString(),
                totalGroupCount = 0,
                relatedGroups = new List<int>(),
                nextRowIndex = maxRows + startRowIndex,
            };
        }

        [HttpGet("{groupId:long}/membership")]
        public async Task<RoleSetInGroupDetailed> GetUserMembershipInGroup(long groupId)
        {
            FeatureCheck();
            var result = await services.groups.GetRoleSetInGroupDetailed(groupId, safeUserSession.userId);
            result.userRole.user.username = safeUserSession.username;
            result.userRole.user.displayName = safeUserSession.username;
            var primaryGroup = await services.groups.GetPrimaryGroupId(safeUserSession.userId);
            if (primaryGroup == groupId)
            {
                result.isPrimary = true;
            }
            return result;
        }

        [HttpGet("{groupId:long}/settings")]
        public async Task<GroupSettingsEntry> GetGroupSettings(long groupId)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            return await services.groups.GetGroupSettings(groupId);
        }

        [HttpPatch("{groupId:long}/settings")]
        public async Task SetGroupSettings(long groupId, [Required, FromBody] GroupSettingsEntry settings)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            await services.groups.SetGroupSettings(groupId, settings);
        }

        [HttpPatch("{groupId:long}/change-owner")]
        [HttpPost("{groupId:long}/change-owner")]
        public async Task ChangeGroupOwner(long groupId, [Required, FromBody] UserId newOwner)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            try
            {
                await services.groups.ChangeGroupOwner(groupId, newOwner.userId, safeUserSession.userId);
            }
            catch (ArgumentException e)
            {
                throw new BadRequestException(0, e.Message);
            }
        }

        [HttpPatch("{groupId:long}/description")]
        [HttpPost("{groupId:long}/description")]
        public async Task SetGroupDescription(long groupId, [Required, FromBody] SetDescriptionRequest request)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            await services.groups.SetGroupDescription(groupId, request.description);
        }

        [HttpGet("{groupId:long}/audit-log")]
        public async Task<RobloxCollectionPaginated<dynamic>> GetAuditLog(long groupId, int limit, string? cursor = null)
        {
            FeatureCheck();
            if (limit is > 100 or < 1) limit = 10;
            var offset = string.IsNullOrWhiteSpace(cursor) ? 0 : int.Parse(cursor);
            await CheckPermission(groupId, GroupPermission.ViewAuditLogs);
            var result = (await services.groups.GetAuditLog(groupId, offset, limit)).AsList();
            return new()
            {
                nextPageCursor = result.Count >= limit ? (limit + cursor).ToString() : null,
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                data = result,
            };
        }

        [HttpPatch("icon")]
        public async Task UpdateGroupIcon([Required, FromQuery] long groupId, [FromForm] IFormFile file)
        {
            FeatureCheck();
            FeatureFlags.FeatureCheck(FeatureFlag.UploadContentEnabled);
            await CheckPermission(groupId, GroupPermission.Owner);
            await services.groups.SetGroupIconFromStream(groupId, file.OpenReadStream(), safeUserSession.userId);
        }

        [HttpGet("{groupId:long}")]
        public async Task<GroupWithShout> GetGroupById(long groupId)
        {
            FeatureCheck();
            return await services.groups.GetGroupWithShoutById(groupId);
        }

        [HttpPost("policies")]
        public dynamic GetGroupPolicies([Required, FromBody] GetGroupPoliciesRequest request)
        {
            FeatureCheck();
            return new
            {
                groups = request.groupIds.Select(c => new
                {
                    canViewGroup = true,
                    groupId = c,
                })
            };
        }

        [HttpPost("create")]
        public async Task<dynamic> CreateGroup([Required, FromForm] CreateGroupRequest request)
        {
            FeatureCheck();
            FeatureFlags.FeatureCheck(FeatureFlag.UploadContentEnabled);
            try
            {
                return await services.groups.CreateGroup(request.name, request.description, request.icon.OpenReadStream(),
                    safeUserSession.userId);
            }
            catch (ArgumentException e)
            {
                throw new RobloxException(400, 0, e.Message);
            }
        }
    }
}
