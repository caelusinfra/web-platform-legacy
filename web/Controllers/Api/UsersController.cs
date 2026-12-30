using Microsoft.AspNetCore.Mvc;
using Aisaka.Services.Exceptions;
using Aisaka.WebCore.Attributes;

namespace Aisaka.Web.Controllers.Api
{
    [ApiController]
    [Route("/users")]
    [Host("api.caelus.lol")]
    public class UsersControllerV1 : ControllerBase
    {
        [HttpGet("get-by-username")]
        public async Task<dynamic> GetUserByUsername(string username)
        {
            var result = (await services.users.MultiGetUsersByUsername(new[] { username })).ToList();
            if (result.Count == 0) return new { success = false, errorMessage = "User not found" };
            var user = result[0];
            return new
            {
                Id = user.id,
                Username = user.name,
                AvatarUri = (string?)null,
                AvatarFinal = false,
                IsOnline = false,
            };
        }

        [HttpGet("{userId:long}")]
        public async Task<dynamic> GetUserById(long userId)
        {
            var result = await services.users.GetUserById(userId);
            return new
            {
                Id = result.userId,
                Username = result.username,
                AvatarUri = (string?)null,
                AvatarFile = false,
                IsOnline = false,
            };
        }

        //TODO: Fetch correct info instead of this being hardcoded?
        [HttpGet("account-info")]
        [HttpPost("account-info")]
        public async Task<dynamic> AccountInfo()
        {
            var userBalance = await services.economy.GetUserBalance(safeUserSession.userId);
            var isAdministrator = await StaffFilterAttribute.IsAdministrator(safeUserSession.userId);

            return new
            {
                UserId = safeUserSession.userId,
                Username = safeUserSession.username,
                DisplayName = safeUserSession.username,
                HasPasswordSet = true,
                Email = isAdministrator ? "internal@roblox.com" : "nope@example.com",
                MembershipType = 0,
                RobuxBalance = userBalance.robux,
                AgeBracket = 0,
                Roles = isAdministrator ? new string[] { "Soothsayer" } : new string[] { },
                EmailNotificationEnabled = false,
                PasswordNotifcationEnabled = false,
            };
        }

        [HttpGet("{userId:long}/canmanage/{placeId:long}")]
        public async Task<dynamic> CanManage(long userId, long placeId)
        {
            var funnypeople = new HashSet<long> { 2, 15, 16, 1 };
            bool canManage;
            try
            {
                canManage = StaffFilterAttribute.IsOwner(userId) || funnypeople.Contains(userId) || await services.assets.CanUserModifyItem(placeId, userId);
            }
            catch (RecordNotFoundException)
            {
                canManage = false;
            }
            return new
            {
                Success = canManage,
                CanManage = canManage
            };
        }
    }
}
