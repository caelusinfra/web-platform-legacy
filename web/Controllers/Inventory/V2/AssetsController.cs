using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Users;
using Aisaka.Models;

namespace Aisaka.Web.Controllers.Inventory
{
    [ApiController]
    [Route("/v2/assets")]
    [Host("inventory.caelus.lol")]
    public class AssetsController : ControllerBase
    {
        [HttpGet("{assetId:long}/owners")]
        public async Task<RobloxCollectionPaginated<OwnershipEntry>> GetAssetOwners(long assetId, [FromQuery] string? cursor = null,
            [FromQuery] int limit = 10, [FromQuery] string sortOrder = "asc")
        {
            var offset = int.TryParse(cursor, out var parsed) ? parsed : 0;
            if (limit is > 100 or < 1) limit = 10;
            if (sortOrder != "asc" && sortOrder != "desc") sortOrder = "asc";

            var result = (await services.inventory.GetOwners(assetId, sortOrder, offset, limit)).ToList();

            // skip private, terminated, etc
            var privacyData =
                (await services.inventory.MultiCanViewInventory(result
                    .Where(c => c.owner != null)
                    .Select(c => c.owner!.id), userSession?.userId ?? 0)
                ).ToList();

            foreach (var user in result)
            {
                var userPrivacy = user.owner == null ? null : privacyData.Find(c => c.userId == user.owner.id);
                if (userPrivacy is not { canView: true })
                {
                    user.owner = null;
                }
            }

            return new(limit, offset, result);
        }
    }
}