using Microsoft.AspNetCore.Mvc;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models.Db;

namespace Aisaka.Web.Controllers.Inventory
{
    [ApiController]
    [Route("/v2/users")]
    [Host("inventory.caelus.lol")]
    public class UsersControllerV2 : ControllerBase
    {
        [HttpGet("{userId}/inventory")]
        public async Task<dynamic> GetUserInventory(long userId, string assetTypes, string? cursor = null, int limit = 10, SortOrder sortOrder = SortOrder.Asc)
        {
            var offset = int.Parse(cursor ?? "0");
            if (limit is > 100 or < 1) limit = 10;
            var assetTypeList = assetTypes.Split(',')
                .Select(a => Enum.Parse<Models.Assets.Type>(a, true))
                .ToList();
            var canView = await services.inventory.CanViewInventory(userId, userSession?.userId ?? 0);
            if (!canView)
                throw new ForbiddenException(11, "You don't have permissions to view the specified user's inventory");

            var sortStr = sortOrder.ToSql();

            List<Dto.Users.InventoryEntry> resultList;
            if (assetTypeList.Count == 1)
            {
                resultList = (await services.inventory.GetInventory(userId, assetTypeList[0], sortStr, limit, offset)).ToList();
            }
            else
            {
                var fetchCountPerType = limit + offset;
                var tasks = assetTypeList.Select(t => services.inventory.GetInventory(userId, t, sortStr, fetchCountPerType, 0));
                var perType = await Task.WhenAll(tasks);
                var merged = perType.SelectMany(x => x).ToList();

                resultList = merged.Skip(offset).Take(limit).ToList();
            }

            return new
            {
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                nextPageCursor = resultList.Count >= limit ? (offset + limit).ToString() : null,
                data = resultList.Select(c => new
                {
                    assetId = c.assetId,
                    name = c.name,
                    assetType = (Models.Assets.Type)c.assetTypeId
                }),
            };
        }

        [HttpGet("{userId}/inventory/{assetTypeId}")]
        public async Task<dynamic> GetUserInventorySpecificType(long userId, long assetTypeId, string? cursor = null, int limit = 10, SortOrder sortOrder = SortOrder.Asc)
        {
            var offset = int.Parse(cursor ?? "0");
            if (limit is > 100 or < 1) limit = 10;
            var canView = await services.inventory.CanViewInventory(userId, userSession?.userId ?? 0);
            if (!canView)
                throw new ForbiddenException(11, "You don't have permissions to view the specified user's inventory");

            var sortStr = sortOrder.ToSql();
            var result = (await services.inventory.GetInventory(userId, (Models.Assets.Type)assetTypeId, sortStr, limit, offset)).ToList();
            var user = await services.users.GetUserById(userId);
            return new
            {
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                nextPageCursor = result.Count >= limit ? (offset + limit).ToString() : null,
                data = result.Select(c => new
                {
                    assetName = c.name,
                    userAssetId = c.userAssetId,
                    assetId = c.assetId,
                    serialNumber = c.serialNumber,
                    owner = new
                    {
                        userId = user.userId,
                        username = user.username,
                        buildersClubMembershipType = "None",
                    }
                }),
            };
        }
    }
}