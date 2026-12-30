using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Ecsv2
{

    [ApiController]
    [Route("/")]
    [Host("ecsv2.caelus.lol")]
    public class Ecsv2Controller : ControllerBase
    {
        [HttpGet("client/pbe")]
        [HttpPost("client/pbe")]
        [HttpGet("mobile/pbe")]
        [HttpPost("mobile/pbe")]
        [HttpGet("reflection/pbe")]
        [HttpPost("reflection/pbe")]
        [HttpGet("studio/pbe")]
        [HttpPost("studio/pbe")]
        [HttpGet("studio/e.png")]
        [HttpPost("studio/e.png")]
        [HttpGet("www/e.png")]
        public ActionResult PBE()
        {
            return Ok();
        }
        
        // implemented cuz client likes to spam this so this might improve network performance?
        [HttpGet("pe")]
        [HttpPost("pe")]
        public dynamic GetPe() 
        {
            return Array.Empty<object>();
        }
    }
}