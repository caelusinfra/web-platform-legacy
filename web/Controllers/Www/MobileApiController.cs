using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/mobileapi")]
    [Host("www.caelus.lol")]
    public class MobileController : ControllerBase
    {
        [HttpGet("check-app-version")]
        [HttpPost("check-app-version")]
        public ActionResult<dynamic> CheckAppVersion()
        {
            return new
            {
                data = new
                {
                    UpgradeAction = "None"
                }
            };
        }
    }
}