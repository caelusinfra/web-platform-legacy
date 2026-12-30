using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.AccountInformation
{
    [ApiController]
    [Route("/v1/users")]
    [Host("accountinformation.caelus.lol")]
    public class UsersControllerV1 : ControllerBase
    {
        [HttpGet("{userId:long}/roblox-badges")]
        public async Task<dynamic> GetRobloxBadges(long userId)
        {
            return await services.inventory.GetUserBadges(userId);
        }
    }
}