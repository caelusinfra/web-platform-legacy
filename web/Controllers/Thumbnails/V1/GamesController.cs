using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Thumbnails;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;

namespace Aisaka.Web.Controllers.Thumbnails
{
    [ApiController]
    [Route("/v1/games")]
    [Host("thumbnails.caelus.lol")]
    public class GamesControllerV1 : ControllerBase
    {
        [HttpGet("icons")]
        public async Task<RobloxCollection<ThumbnailEntry>> GetGameIcons(string universeIds)
        {
            var parsed = universeIds.Split(",").Select(long.Parse).Distinct().ToList();
            if (parsed.Count is > 200 or < 0) throw new BadRequestException();
            var result = await services.thumbnails.GetGameIcons(parsed);
            return new()
            {
                data = result,
            };
        }

        [HttpGet("multiget/thumbnail")]
        public async Task<RobloxCollection<ThumbnailEntry>> GetGameMultigetThumbnail(
            string universeIds,
            string? size = null,
            string? format = null,
            bool? isCircular = null)
        {
            _ = isCircular;
            if (!string.IsNullOrWhiteSpace(format) && !AvatarHeadshotFormats.Contains(format))
                throw new BadRequestException(2,
                    "The requested image format is invalid. Please see documentation for valid thumbnail format parameter name and values.");

            if (!string.IsNullOrWhiteSpace(size) && !GameMultigetThumbnailSizes.Contains(size))
                throw new BadRequestException(3,
                    "The requested size is invalid. Please see documentation for valid thumbnail size parameter name and format.");

            if (string.IsNullOrWhiteSpace(universeIds))
                throw new BadRequestException(4, "The requested Ids are invalid, of an invalid type or missing.");

            var parsed = universeIds.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(long.Parse).Distinct().ToList();
            if (parsed.Count > 200)
                throw new BadRequestException(1, "There are too many requested Ids.");

            var result = await services.assets.MultiGetUniverseGameThumbnails(parsed);
            return new RobloxCollection<ThumbnailEntry> { data = result };
        }

        private static readonly HashSet<string> AvatarHeadshotFormats = new(StringComparer.OrdinalIgnoreCase)
        {
            "Png", "Jpeg", "Webp",
        };

        private static readonly HashSet<string> GameMultigetThumbnailSizes = new(StringComparer.Ordinal)
        {
            "480x270", "576x324", "768x432", "960x540", "1920x1080",
        };
    }
}