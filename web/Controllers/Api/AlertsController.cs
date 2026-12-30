using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Api
{
    [ApiController]
    [Route("/alerts")]
    [Host("api.caelus.lol")]
    public class AlertsController : ControllerBase
    {
        [HttpGet("alert-info")]
        public async Task<dynamic> GetAlert()
        {
            var alert = await services.users.GetGlobalAlert();
            return new
            {
                IsVisible = alert != null,
                Text = alert?.message ?? "",
                LinkText = "",
                LinkUrl = alert?.url ?? "",
            };
        }
    }
}