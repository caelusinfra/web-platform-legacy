using Microsoft.AspNetCore.Mvc;
using Aisaka.Services.Exceptions;
using Aisaka.WebCore.Exceptions;
using Aisaka.WebCore.Attributes;

namespace Aisaka.Web.Controllers.Develop
{
    [ApiController]
    [Route("/v1/user")]
    [Host("develop.caelus.lol")]
    public class UserControllerV1 : ControllerBase
    {
        [HttpGet("is-verified-creator")]
        public dynamic IsVerifiedCreator()
        {
            return new
            {
                isVerifiedCreator = true,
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

        [HttpGet("{userId:long}/is-admin-developer-console-enabled")]
        public async Task<dynamic> IsAdminDeveloperConsoleEnabled(long userId)
        {
            var placeHeader = Request.Headers["Roblox-Place-Id"].FirstOrDefault()
                              ?? Request.Headers["roblox-place-id"].FirstOrDefault();
            if (string.IsNullOrEmpty(placeHeader) || !long.TryParse(placeHeader, out var placeId) || placeId <= 0)
                throw new BadRequestException(0, "Missing Roblox-Place-Id Header");

            var funnypeople = new HashSet<long> { 2, 15, 16, 1 };
            bool enabled;
            try
            {
                enabled = StaffFilterAttribute.IsOwner(userId) || funnypeople.Contains(userId)
                    || await services.assets.CanUserModifyItem(placeId, userId);
            }
            catch (RecordNotFoundException)
            {
                enabled = StaffFilterAttribute.IsOwner(userId) || funnypeople.Contains(userId);
            }

            return new { isAdminDeveloperConsoleEnabled = enabled };
        }

        [HttpGet("groups/canmanage")]
        public dynamic CanManageGroup()
        {
            return new
            {
                data = new List<object>()
            };
        }
    }
}