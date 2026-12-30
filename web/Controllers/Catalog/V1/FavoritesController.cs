using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Assets;

namespace Aisaka.Web.Controllers.Catalog
{
    [ApiController]
    [Route("/v1/favorites")]
    [Host("catalog.caelus.lol")]
    public class FavoritesControllerV1 : ControllerBase
    {
        [HttpGet("users/{userId:long}/assets/{assetId:long}/favorite")]
        public async Task<FavoriteEntry?> GetFavoriteStatus(long userId, long assetId)
        {
            return await services.assets.GetFavoriteStatus(safeUserSession.userId, assetId);
        }

        [HttpPost("users/{userId:long}/assets/{assetId:long}/favorite")]
        public async Task<IActionResult> CreateFavorite(long userId, long assetId)
        {
            if (!await services.cooldown.TryIncrementBucketCooldown($"CreateFavorite:{safeUserSession.userId}", 5, TimeSpan.FromMinutes(5)))
                return StatusCode(429);
            await services.assets.CreateFavorite(safeUserSession.userId, assetId);
            return Ok();
        }

        [HttpDelete("users/{userId:long}/assets/{assetId:long}/favorite")]
        public async Task<IActionResult> DeleteFavorite(long userId, long assetId)
        {
            if (!await services.cooldown.TryIncrementBucketCooldown($"DeleteFavorite:{safeUserSession.userId}", 5, TimeSpan.FromMinutes(5)))
                return StatusCode(429);
            await services.assets.DeleteFavorite(safeUserSession.userId, assetId);
            return Ok();
        }
    }
}