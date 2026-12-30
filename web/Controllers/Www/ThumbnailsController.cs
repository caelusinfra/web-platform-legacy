using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/")]
    [Host("www.caelus.lol")]
    public class ThumbnailsController : ControllerBase
    {
        [HttpGet("avatar-thumbnail/json")]
        public async Task<dynamic> GetAvatarThumbnailJson([Required, FromQuery] long userId)
        {
            var result = (await services.thumbnails.GetUserThumbnails(new[] { userId })).ToList();
            return new
            {
                Url = $"{result[0].imageUrl}",
                Final = true,
                SubstitutionType = 0
            };
        }

        [HttpGet("thumbs/avatar.ashx")]
        [HttpGet("avatar-thumbnail/image")]
        public async Task<RedirectResult> GetAvatarThumbnail(long userId)
        {
            var result = (await services.thumbnails.GetUserThumbnails(new[] {userId})).ToList();
            
            if (result.Count == 0)
                return new RedirectResult("/img/placeholder.png", false);
            
            var safeUrl = result[0].imageUrl ?? "/img/placeholder.png";
            return new RedirectResult(safeUrl, false);
        }
    
        [HttpGet("headshot-thumbnail/image")]
        [HttpGet("thumbs/avatar-headshot.ashx")]
        public async Task<RedirectResult> GetAvatarHeadShot(long userId)
        {
            var result = (await services.thumbnails.GetUserHeadshots(new[] {userId})).ToList();
            if (result.Count == 0)
                return new RedirectResult("/img/placeholder.png", false);
            return new RedirectResult(result[0].imageUrl ?? "/img/placeholder.png", false);
        }
    
            
        [HttpGet("thumbs/asset.ashx")]
        [HttpGet("asset-thumbnail/image")]
        public async Task<RedirectResult> GetAssetThumbnail([Required] long assetId)
        {
            var result = (await services.thumbnails.GetAssetThumbnails(new[] {assetId})).ToList();
            if (result.Count == 0 || result[0].imageUrl == null)
                return new RedirectResult("/img/placeholder.png", false);
            return new RedirectResult(result[0].imageUrl ?? "/img/placeholder.png", false);
        }
    }
}