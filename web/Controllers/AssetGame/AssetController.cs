using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.AssetGame
{
    [ApiController]
    [Route("/asset")]
    [Host("assetgame.caelus.lol")]
    public class AssetController : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult> GetAssetById(long id, long? assetversionid = null)
        {
            return Redirect($"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id=" + id + (assetversionid.HasValue ? ("&versionId=" + assetversionid.Value) : ""));
        }
    }
}