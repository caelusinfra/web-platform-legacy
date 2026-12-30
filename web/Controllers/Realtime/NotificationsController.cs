using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Realtime
{
    [ApiController]
    [Route("/notifications")]
    [Host("realtime.caelus.lol")]
    public class RealtimeController : ControllerBase
    {
        //TODO: remove if unnecessary
        [HttpGet("signalr/negotiate")]
        [HttpGet("negotiate")]
        public OkResult TelemetryFunctions()
        {
            return Ok();
        }
    }
}