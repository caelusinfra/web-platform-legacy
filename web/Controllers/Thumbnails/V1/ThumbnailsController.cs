using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Thumbnails;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Web.WebsiteModels.Thumbnails;

namespace Aisaka.Web.Controllers.Thumbnails
{
    [ApiController]
    [Route("/v1")]
    [Host("thumbnails.caelus.lol")]
    public class ThumbnailsControllerV1 : ControllerBase
    {
        [HttpGet("assets")]
        public async Task<RobloxCollection<ThumbnailEntry>> GetAssetThumbnails(string assetIds)
        {
            var parsed = assetIds.Split(",").Select(long.Parse).Distinct().ToList();
            if (parsed.Count is > 200 or < 0) throw new BadRequestException();
            var result = await services.thumbnails.GetAssetThumbnails(parsed);
            return new RobloxCollection<ThumbnailEntry>
            {
                data = result,
            };
        }

        [HttpPost("batch")]
        public async Task<RobloxCollection<dynamic>> BatchThumbnailsRequestRobloxApi(IEnumerable<BatchRequestEntry> request)
        {
            var thumbs = request.ToList();
            var tasks = new List<Task<IEnumerable<dynamic>>>
            {
                MultiGetThumbnailsGeneric(thumbs, "AvatarThumbnail", services.thumbnails.GetUserThumbnails),
                MultiGetThumbnailsGeneric(thumbs, "AvatarHeadShot", services.thumbnails.GetUserHeadshots),
                MultiGetThumbnailsGeneric(thumbs, "Avatar", services.thumbnails.GetUserThumbnails),
                MultiGetThumbnailsGeneric(thumbs, "GameIcon", services.thumbnails.GetGameIcons),
                MultiGetThumbnailsGeneric(thumbs, "AssetThumbnail", services.thumbnails.GetAssetThumbnails),
                MultiGetThumbnailsGeneric(thumbs, "Asset", services.thumbnails.GetAssetThumbnails),
                MultiGetThumbnailsGeneric(thumbs, "Outfit", services.thumbnails.GetUserOutfitThumbnails),
            };
            var allResults = await Task.WhenAll(tasks);
            return new RobloxCollection<dynamic>()
            {
                data = allResults.SelectMany(x => x),
            };
        }

        private async Task<IEnumerable<dynamic>> MultiGetThumbnailsGeneric(List<BatchRequestEntry> thumbs, string type, Func<IEnumerable<long>, Task<IEnumerable<ThumbnailEntry>>> method)
        {
            var idList = thumbs.Where(c => c.type == type).Select(c => c.targetId).ToList();
            if (idList.Count == 0) return Array.Empty<dynamic>();

            return (await method(idList)).Select(c => new
            {
                imageUrl = c.imageUrl,
                state = c.state,
                targetId = c.targetId,
                version = c.version ?? "",
                type = type,
                requestId = thumbs.Find(v => v.targetId == c.targetId && v.type == type)?.requestId,
            });
        }
    }
}