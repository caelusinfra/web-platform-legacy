using Microsoft.AspNetCore.Mvc;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models.Assets;
using Aisaka.Services.Exceptions;

namespace Aisaka.Web.Controllers.Inventory
{
    [ApiController]
    [Route("/v2/inventory")]
    [Host("inventory.caelus.lol")]
    public class InventoryControllerV2 : ControllerBase
    {
        [HttpDelete("asset/{assetId:long}")]
        public async Task DeleteAssetFromInventory(long assetId)
        {
            long userId = safeUserSession.userId;

            Dto.Assets.MultiGetEntry asset;
            try
            {
                asset = await services.assets.GetAssetCatalogInfo(assetId);
            }
            catch (RecordNotFoundException)
            {
                throw new NotFoundException(1, "This item does not exist.");
            }

            if ((asset.creatorType == CreatorType.User && asset.creatorTargetId == userId) ||
                asset.itemRestrictions.Contains("Limited") ||
                asset.itemRestrictions.Contains("LimitedUnique"))
            {
                throw new ForbiddenException(3, "This item is not allowed to be deleted.");
            }

            var ownedCopies = (await services.users.GetUserAssets(userId, assetId)).ToList();
            if (!ownedCopies.Any())
                throw new ForbiddenException(2, "You don't own this item.");

            throw new NotImplementedException("Soon.");
        }
    }
}