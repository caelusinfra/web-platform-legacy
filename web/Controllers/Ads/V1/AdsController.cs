using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Ads
{
    [ApiController]
    [Route("/v1")]
    [Host("ads.caelus.lol")]
    public class AdsControllerV1 : ControllerBase
    {
        [HttpGet("sponsored-pages")]
        public dynamic GetSponsoredPages()
        {
            return new
            {
                data = new int[] { },
            };
        }
    }
}