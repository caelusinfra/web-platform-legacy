using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Apis
{
    [ApiController]
    [Route("/maintenance-status/v1")]
    [Host("apis.caelus.lol")]
    public class MaintenanceStatusController : ControllerBase
    {
        [HttpGet("alerts/alert-info")]
        public async Task<IActionResult> GetAlert()
        {
            var alert = await services.users.GetGlobalAlert();
            return Ok(new
            {
                IsVisible = alert != null,
                Text = alert?.message ?? "",
                LinkText = "",
                LinkUrl = alert?.url ?? "",
            });
        }
    }
}
