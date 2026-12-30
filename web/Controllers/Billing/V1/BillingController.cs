using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Billing
{
    [ApiController]
    [Route("/v1")]
    [Host("billing.caelus.lol")]
    public class BillingControllerV1 : ControllerBase
    {
        [HttpPost("promocodes/redeem")]
        public dynamic RedeemPromoCode()
        {
            //TODO: implement promocodes?
            return new
            {
                success = false,
                errorMsg = "Invalid promo code.",
                successMsg = (string?)null,
            };
        }
    }
}