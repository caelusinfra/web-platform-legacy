using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Api
{
    [ApiController]
    [Route("/gametransactions")]
    [Host("api.caelus.lol")]
    public class GameTransactionsController : ControllerBase
    {
        [HttpGet("getpendingtransactions")]
        public async Task<dynamic> GetPendingTransactions(long placeId, long playerId)
        {
            // what do you do?
            return Array.Empty<dynamic>();
        }
    }
}