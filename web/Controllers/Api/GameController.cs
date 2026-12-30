using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Api
{
    [ApiController]
    [Route("/game")]
    [Host("api.caelus.lol")]
    public class GameController : ControllerBase
    {
        [HttpGet("players/{userId:long}")]
        public ActionResult<dynamic> ChatFilter(long userId)
        {
            return new { ChatFilter = "blacklist" };
        }
    }
}