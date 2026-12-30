using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Users;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Models.Assets;
using Aisaka.Models.Groups;
using Aisaka.Services.Exceptions;

namespace Aisaka.Web.Controllers.Economy
{
    [ApiController]
    [Route("/v2/groups")]
    [Host("economy.caelus.lol")]
    public class GroupsControllerV2 : ControllerBase
    {
        [HttpGet("{groupId:long}/transaction-totals")]
        public async Task<UserTransactionTotals> GetTransactionGroupTotals(string timeFrame, string transactionType, long groupId)
        {
            if (transactionType != "summary")
                throw new BadRequestException();
            var timeSpan = timeFrame == "day" ? TimeSpan.FromDays(1) :
                timeFrame == "week" ? TimeSpan.FromDays(7) :
                timeFrame == "month" ? TimeSpan.FromDays(30) : TimeSpan.FromDays(365);

            var owner = await services.groups.GetGroupById(groupId);
            if (owner.owner == null || owner.owner.userId != safeUserSession.userId)
                throw new RobloxException(403, 0, "Forbidden");

            return await services.economy.GetGroupTransactionTotals(groupId, timeSpan);
        }

        [HttpGet("{groupId:long}/transactions")]
        public async Task<RobloxCollectionPaginated<dynamic>> GetGroupTransactions(long groupId, string transactionType, int limit = 50, string? cursor = null)
        {
            // todo: what is the correct perm for viewing transactions?
            if (userSession == null ||
                !await services.groups.DoesUserHavePermission(userSession.userId, groupId, GroupPermission.SpendGroupFunds))
                throw new RobloxException(401, 0, "Forbidden");

            return await TransactionHelper.GetTransactions(groupId, CreatorType.Group, transactionType, limit, services.economy, cursor);
        }
    }
}