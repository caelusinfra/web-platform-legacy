using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Auth
{
    [ApiController]
    [Route("/v2")]
    [Host("auth.caelus.lol")]
    public class AuthenticationControllerV2 : ControllerBase
    {
        [HttpGet("metadata")]
        public dynamic GetMetadata()
        {
            return new
            {
                cookieLawNoticeTimeout = 20 * 1000,
            };
        }
    }
}