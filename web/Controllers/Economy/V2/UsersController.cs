using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Users;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Models.Assets;

namespace Aisaka.Web.Controllers.Economy
{
    [ApiController]
    [Route("/v2/users")]
    [Host("economy.caelus.lol")]
    public class UsersControllerV2 : ControllerBase
    {
        [HttpGet("{userId:long}/transaction-types")]
        public dynamic GetTransactionTypes()
        {
            return new
            {
                HasPurchase = true,
                HasSale = true,
                HasPremiumStipend = true,
                // below is always going to be false
                HasAffiliateSale = false,
                HasGroupPayout = false,
                HasCurrencyPurchase = false,
                HasTradeRobux = false,

                HasEngagementPayout = false,
                // might be enabled when groups are added (?)
                HasGroupEngagementPayout = false,
                HasAdSpend = false,
                HasDevEx = false,
                HasIndividualToGroup = false,
            };
        }

        [HttpGet("{userId:long}/transactions")]
        public async Task<RobloxCollectionPaginated<dynamic>> GetTransactions(long userId, string transactionType, int limit = 50, string? cursor = null)
        {
            if (userSession == null || userId != userSession.userId)
                throw new ForbiddenException();
            return await TransactionHelper.GetTransactions(userId, CreatorType.User, transactionType, limit, services.economy, cursor);
        }

        [HttpGet("{userId:long}/transaction-totals")]
        public async Task<UserTransactionTotals> GetTransactionTotals(long userId, string timeFrame, string transactionType)
        {
            if (userSession == null || userId != userSession.userId)
                throw new ForbiddenException();

            if (transactionType != "summary")
                throw new BadRequestException();
            var timeSpan = timeFrame == "day" ? TimeSpan.FromDays(1) :
                timeFrame == "week" ? TimeSpan.FromDays(7) :
                timeFrame == "month" ? TimeSpan.FromDays(30) : TimeSpan.FromDays(365);
            return await services.economy.GetTransactionTotals(userId, timeSpan);
        }
    }
}