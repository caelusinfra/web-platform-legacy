using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Users;
using Aisaka.WebCore.Exceptions;
using Aisaka.Services.App.FeatureFlags;

namespace Aisaka.Web.Controllers.Economy
{
    [ApiController]
    [Route("/v1/users")]
    [Host("economy.caelus.lol")]
    public class UsersControllerV1 : ControllerBase
    {
        private void FeatureCheck()
        {
            FeatureFlags.FeatureCheck(FeatureFlag.EconomyEnabled);
        }

        [HttpGet("{userId:long}/currency")]
        public async Task<dynamic> GetUserCurrency(long userId)
        {
            FeatureCheck();
            if (userSession == null || userId != userSession.userId)
                throw new ForbiddenException();
            return await services.economy.GetUserBalance(userId);
        }

        [HttpGet("{userId}/revenue/summary/{timePeriod}")]
        public async Task<EconomySummary> GetMyRevenueSummary(string timePeriod)
        {
            FeatureCheck();
            // Ugliest one-liner in history award goes to...
            var startDate = DateTime.UtcNow.Subtract(TimeSpan.FromDays(timePeriod == "day" ? 1 : timePeriod == "week" ? 7 : timePeriod == "month" ? 30 : timePeriod == "year" ? 365 : 0));
            return await services.users.GetTransactionSummary(safeUserSession.userId, startDate);
        }


    }
}