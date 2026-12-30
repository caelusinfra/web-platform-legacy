using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Users;
using Aisaka.WebCore.Exceptions;
using Aisaka.Exceptions.Services.Users;
using Aisaka.Models;
using Aisaka.Models.Users;
using Aisaka.Services.Exceptions;
using Aisaka.WebCore.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Aisaka.Web.Controllers.Users
{
    [ApiController]
    [Route("/v1")]
    [Host("users.caelus.lol")]
    public class UsersControllerV1 : ControllerBase
    {
        [HttpPost("users")]
        public async Task<dynamic> MultiGetUsersById([Required, FromBody] MultiGetRequest request)
        {
            var ids = request.userIds.ToList();
            if (ids.Count > 200 || ids.Count < 1)
            {
                throw new BadRequestException(0, "Invalid IDs");
            }

            var result = await services.users.MultiGetUsersById(ids);
            return new
            {
                data = result,
            };
        }

        [HttpGet("users/{userId:long}")]
        public async Task<dynamic> GetUserById(long userId)
        {
            var info = await services.users.GetUserById(userId);
            var isBanned =
                info.accountStatus != AccountStatus.Ok &&
                info.accountStatus != AccountStatus.MustValidateEmail &&
                info.accountStatus != AccountStatus.Suppressed;

            return new
            {
                id = info.userId,
                name = info.username,
                displayName = string.IsNullOrEmpty(info.displayName) ? info.username : info.displayName,
                //hasVerifiedBadge = info.isVerified,
                info.description,
                info.created,
                isBanned,
            };
        }

        [HttpGet("users/{userId:long}/status")]
        public async Task<dynamic> GetUserStatus([Required] long userId)
        {
            var result = await services.users.GetUserStatus(userId);
            if (string.IsNullOrEmpty(result.status))
            {
                return new
                {
                    status = (string?)null,
                };
            }

            return result;
        }

        [HttpPatch("users/{userId:long}/status")]
        public async Task SetUserStatus([Required, FromBody] SetStatusRequest request)
        {
            try
            {
                await services.users.SetUserStatus(safeUserSession.userId, request.status);
            }
            catch (Exception e) when (e is StatusTooLongException or StatusTooShortException)
            {
                throw new RobloxException(400, 2, "Invalid request");
            }
        }

        [HttpGet("users/{userId:long}/username-history")]
        public async Task<RobloxCollectionPaginated<Aisaka.Web.WebsiteModels.Users.PreviousUsernameEntry>> GetPreviousUsernames([Required] long userId, int limit = 100, string? cursor = null)
        {
            var userInfo = await services.users.GetUserById(userId);
            if (userInfo.IsDeleted()) throw new RobloxException(400, 0, "User is invalid or does not exist");
            var entries = (await services.users.GetPreviousUsernames(userId)).Select(c => new WebsiteModels.Users.PreviousUsernameEntry(c.username));
            return new()
            {
                data = entries,
            };
        }

        [HttpGet("users/authenticated")]
        public async Task<dynamic> GetMySession()
        {
            if (userSession is null) throw new UnauthorizedException();
            return new
            {
                id = userSession.userId,
                name = userSession.username,
                displayName = string.IsNullOrEmpty(userSession.displayName) ? userSession.username : userSession.displayName,
                isStaff = StaffFilterAttribute.IsOwner(userSession.userId) || (await StaffFilterAttribute.GetPermissions(userSession.userId)).Any()
            };
        }

        [HttpGet("users/authenticated/app-launch-info")]
        public async Task<dynamic> AuthenticatedAppLaunchInfo()
        {
            if (userSession is null) throw new UnauthorizedException();
            return new
            {
                id = userSession.userId,
                name = userSession.username,
                displayName = userSession.username,
                countryCode = "US",
                ageBracket = 0
            };
        }

        [HttpPost("usernames/users")]
        public async Task<dynamic> MultiGetUsersByUsername([Required, FromBody] MultiGetByNameRequest request)
        {
            var names = request.usernames.ToList();
            if (names.Count > 200 || names.Count < 1)
            {
                throw new BadRequestException(0, "Invalid Usernames");
            }

            var result = await services.users.MultiGetUsersByUsername(request.usernames);
            return new
            {
                data = result,
            };
        }
    }
}