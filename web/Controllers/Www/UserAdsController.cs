using Microsoft.AspNetCore.Mvc;
using Aisaka.Libraries.Assets;
using Aisaka.Models.Assets;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/userads")]
    [Host("www.caelus.lol")]
    public class UserAdsController : ControllerBase
    {
        [HttpGet("redirect")]
        public async Task<IActionResult> AdRedirect(string data)
        {
            // please ignore the "url" half of data string, it is legacy and should not be trusted
            var decoded = System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(data));
            var arr = decoded.Split("|");
            var adId = long.Parse(arr[0]);
            var ad = await services.assets.GetAdvertisementById(adId);
            // if the ad isn't running, don't report it as a click.
            // maybe someone clicked after leaving their computer online overnight or something?
            if (ad.isRunning)
            {
                await services.assets.IncrementAdvertisementClick(ad.id);
            }
            switch (ad.targetType)
            {
                case UserAdvertisementTargetType.Asset:
                    var itemData = await services.assets.GetAssetCatalogInfo(ad.targetId);
                    var redirectUrl = "/catalog/" + itemData.id + "/" + UrlUtilities.ConvertToSeoName(itemData.name);
                    return Redirect(redirectUrl);
                case UserAdvertisementTargetType.Group:
                    return Redirect("/groups?gid=" + ad.targetId);
                default:
                    throw new NotImplementedException();
            }
        }
    }
}