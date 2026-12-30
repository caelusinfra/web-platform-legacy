using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Apis
{
    [ApiController]
    [Route("/browser-tracker-api")]
    [Host("apis.caelus.lol")]
    public class BrowserTrackerController : Controller
    {
        [HttpPost("device/initialize")]
        public IActionResult DeviceInitialize()
        {
            return Ok(new {
                browserTrackerId = (string)null,
                appDeviceIdentifier = (string)null
            });
        }
    }
}
