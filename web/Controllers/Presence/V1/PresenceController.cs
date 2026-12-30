using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Users;
using Aisaka.Web.WebsiteModels.Users;

namespace Aisaka.Web.Controllers.Presence
{
    [ApiController]
    [Route("/v1/presence")]
    [Host("presence.caelus.lol")]
    public class PresenceControllerV1 : ControllerBase
    {
        [HttpPost("register-app-presence")]
        public async Task RegisterPresence()
        {
            //TODO: implement this unless it does nothing beneficial
        }

        [HttpPost("users")]
        public async Task<GetPresenceResponse> MultiGetOnlineStatus([Required, FromBody] PresenceRequest req)
        {
            var result = await services.users.MultiGetPresence(req.userIds);
            return new()
            {
                userPresences = result,
            };
        }
    }
}