using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Users;
using Aisaka.Models.Assets;
using Aisaka.Models.Groups;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services.Exceptions;

namespace Aisaka.Web.Controllers.Economy
{
    [ApiController]
    [Route("/v1/groups")]
    [Host("economy.caelus.lol")]
    public class GroupsControllerV1 : ControllerBase
    {
        private void FeatureCheck()
        {
            FeatureFlags.FeatureCheck(FeatureFlag.EconomyEnabled);
        }

        [HttpGet("{groupId:long}/addfunds/allowed")]
        public dynamic CanAddFundsToGroup()
        {
            FeatureCheck();
            return false;
        }

        [HttpGet("{groupId:long}/currency")]
        public async Task<UserEconomy> GetGroupCurrency(long groupId)
        {
            FeatureCheck();
            var canViewFunds =
                await services.groups.DoesUserHavePermission(safeUserSession.userId, groupId,
                    GroupPermission.SpendGroupFunds);
            if (!canViewFunds)
                throw new RobloxException(401, 0, "Unauthorized");

            return await services.economy.GetBalance(CreatorType.Group, groupId);
        }

        [HttpGet("{groupId}/users-payout-eligibility")]
        public async Task<dynamic> GetUserPayoutEligibility(long groupId, string userIds)
        {
            var ids = userIds.Split(",").Select(long.Parse).Distinct();
            var result = new Dictionary<string, string>();
            foreach (var id in ids)
            {
                result[id.ToString()] = "Eligible";
            }
            return new
            {
                usersGroupPayoutEligibility = result,
            };
        }

        [HttpGet("{groupId:long}/revenue/summary/{timePeriod}")]
        public dynamic GetGroupRevenueSummary(long groupId, string timePeriod)
        {
            FeatureCheck();
            return new
            {
                premiumPayouts = 0,
                groupPremiumPayouts = 0,
                recurringRobuxStipend = 0,
                itemSaleRobux = 0,
                purchasedRobux = 0,
                tradeSystemRobux = 0,
                pendingRobux = 0,
                groupPayoutRobux = 0,
                individiualToGroupRobux = 0,
            };
        }
    }
}