using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.ClientTelemetry
{
    [ApiController]
    [Route("/")]
    [Host("client-telemetry.caelus.lol")]
    public class ClientTelemetryController : ControllerBase
    {
        [HttpGet]
        [HttpPost]
        public ActionResult fuckoffanddie()
        {
            return Ok();
        }
    }
}