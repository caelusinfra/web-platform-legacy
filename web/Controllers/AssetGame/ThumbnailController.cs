using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.AssetGame
{
    [ApiController]
    [Route("/")]
    [Host("assetgame.caelus.lol")]
    public class ThumbnailController : ControllerBase
    {
        [HttpGet("headshot-thumbnail/image")]
        public async Task<RedirectResult> GetAvatarHeadShot(long userId)
        {
            var result = (await services.thumbnails.GetUserHeadshots(new[] { userId })).ToList();
            if (result.Count == 0)
                return new RedirectResult("/img/placeholder.png", false);

            var safeUrl = result[0].imageUrl ?? "/img/placeholder.png";
            return new RedirectResult(safeUrl, false);
        }

        [HttpGet("avatar-thumbnail/image")]
        public async Task<RedirectResult> GetAvatarThumbnail(long userId)
        {
            var result = (await services.thumbnails.GetUserThumbnails(new[] { userId })).ToList();
            if (result.Count == 0)
                return new RedirectResult("/img/placeholder.png", false);

            var safeUrl = result[0].imageUrl ?? "/img/placeholder.png";
            return new RedirectResult(safeUrl, false);
        }
    }
}