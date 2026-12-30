using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.PremiumFeatures
{
    [ApiController]
    [Route("/v1")]
    [Host("premiumfeatures.caelus.lol")]
    public class PremiumFeaturesControllerV1 : ControllerBase
    {
        //TODO: remove unless this actually does something useful
        [HttpGet("products")]
        public dynamic GetProducts()
        {
            // todo: maybe?
            // see: services/api/src/services/Billing.ts
            throw new NotImplementedException();
        }
    }
}