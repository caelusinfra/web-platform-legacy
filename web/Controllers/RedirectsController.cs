using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers
{
    [ApiController]
    [Route("/")]
    [Host("www.caelus.lol")]
    public class RedirectsController : ControllerBase
    {
        [HttpGet("abusereport/UserProfile"), HttpGet("abusereport/asset"), HttpGet("abusereport/user"), HttpGet("abusereport/users")]
        public IActionResult ReportAbuseRedirect()
        {
            return new RedirectResult("/internal/report-abuse");
        }

        [HttpGet("download")]
        public IActionResult DownloadRedirect()
        {
            return new RedirectResult("/internal/download");
        }

        [HttpGet("auth/submit")]
        public RedirectResult SubmitAuth(string auth)
        {
            return new RedirectResult("/");
        }

        [HttpGet("auth/discord")]
        public ActionResult DiscordAuth()
        {
            return Redirect($"https://discord.gg/caelus");
        }
    }
}