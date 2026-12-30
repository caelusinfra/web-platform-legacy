using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Api
{
    [ApiController]
    [Route("/developerproducts")]
    [Host("api.caelus.lol")]
    public class DeveloperProductsController : ControllerBase
    {
        // TODO: implement dev products
        [HttpGet("list")]
        public async Task<dynamic> GetDeveloperProducts(long page, long? placeId, long? universeId)
        {
            return new {};
        }
    }
}