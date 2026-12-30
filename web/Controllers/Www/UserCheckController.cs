using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/usercheck")]
    [Host("www.caelus.lol")]
    public class UserCheckController : ControllerBase
    {
        //TOOD: remove
        [HttpGet("show-tos")]
        public dynamic GetIsTosCheckRequired()
        {
            return new
            {
                success = true,
            };
        }
    }
}