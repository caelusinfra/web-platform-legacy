using Microsoft.AspNetCore.Mvc;
using Aisaka.Models.Assets;

namespace Aisaka.Web.Controllers.Api
{
    [ApiController]
    [Route("/currency")]
    [Host("api.caelus.lol")]
    public class CurrencyController : ControllerBase
    {
        [HttpGet("balance")]
        public async Task<dynamic> GetBalance()
        {
            return await services.economy.GetBalance(CreatorType.User, safeUserSession.userId);
        }
    }
}