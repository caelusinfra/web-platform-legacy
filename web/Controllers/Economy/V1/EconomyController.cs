using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers
{
    [ApiController]
    [Route("/v1")]
    [Host("economy.caelus.lol")]
    public class EconomyControllerV1 : ControllerBase
    {
        [HttpGet("resale-tax-rate")]
        public dynamic GetResaleTaxRate()
        {
            return new
            {
                taxRate = 0.3,
                minimumFee = 1,
            };
        }
    }
}