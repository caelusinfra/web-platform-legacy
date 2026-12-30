using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models.Assets;
using Aisaka.Models.Economy;
using Aisaka.Models.Groups;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services.Exceptions;
using Aisaka.Web.WebsiteModels.Groups;

namespace Aisaka.Web.Controllers.Groups
{
    [ApiController]
    [Route("/v1/groups")]
    [Host("groups.caelus.lol")]
    public class PayoutsControllerV1 : ControllerBase
    {
        private void FeatureCheck() => FeatureFlags.FeatureCheck(FeatureFlag.GroupsEnabled);

        private async Task CheckPermission(long groupId, GroupPermission permission)
        {
            if (userSession == null || !await services.groups.DoesUserHavePermission(userSession.userId, groupId, permission))
                throw new ForbiddenException();
        }

        [HttpGet("{groupId:long}/payouts")]
        public async Task<dynamic> GetGroupPayouts(long groupId)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.Owner);
            return new { data = new List<int>() };
        }

        [HttpGet("{groupId:long}/payout-restriction")]
        public async Task<dynamic> GetPayoutRestriction(long groupId)
        {
            FeatureCheck();
            await CheckPermission(groupId, GroupPermission.SpendGroupFunds);
            return new
            {
                canUseRecurringPayout = false,
                canUseOneTimePayout = true,
            };
        }

        [HttpPost("{groupId:long}/payouts")]
        public async Task PerformPayout(long groupId, [Required, FromBody] PayoutRequest request)
        {
            FeatureCheck();
            FeatureFlags.FeatureCheck(FeatureFlag.EconomyEnabled, FeatureFlag.GroupPayoutsEnabled);
            if (request.PayoutType != "FixedAmount")
                throw new RobloxException(400, 0, "Feature is not supported");

            foreach (var user in request.Recipients)
            {
                if (user.recipientType != CreatorType.User)
                    throw new RobloxException(400, 0, "One or more recipients are not valid");
                await services.groups.PayoutGroupFunds(groupId, safeUserSession.userId, user.recipientId, user.amount,
                    CurrencyType.Robux);
            }
        }
    }
}
