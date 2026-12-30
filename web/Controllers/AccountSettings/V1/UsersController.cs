using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.AccountSettings
{
    [ApiController]
    [Route("/v1/users")]
    [Host("accountsettings.caelus.lol")]
    public class UsersControllerV1 : ControllerBase
    {
        [HttpGet("get-blocked-users")]
        public async Task<dynamic> GetBlockedUsers()
        {
            //TODO: implement blocking users in the first place lol
            return new {};
        }
    }
}