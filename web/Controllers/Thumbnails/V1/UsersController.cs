using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Thumbnails;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;

namespace Aisaka.Web.Controllers.Thumbnails
{
    [ApiController]
    [Route("/v1/users")]
    [Host("thumbnails.caelus.lol")]
    public class UsersControllerV1 : ControllerBase
    {
        [HttpGet("avatar-headshot")]
        public async Task<RobloxCollection<ThumbnailEntry>> GetUserHeadshots(
            string userIds,
            string? size = null,
            string? format = null,
            bool? isCircular = null)
        {
            // Roblox returns 400 for circular=true; mobile clients often send it anyway — we only store square PNGs.
            _ = isCircular;

            if (!string.IsNullOrWhiteSpace(format) && !AvatarHeadshotFormats.Contains(format))
                throw new BadRequestException(2,
                    "The requested image format is invalid. Please see documentation for valid thumbnail format parameter name and values.");

            if (!string.IsNullOrWhiteSpace(size) && !AvatarHeadshotSizes.Contains(size))
                throw new BadRequestException(3,
                    "The requested size is invalid. Please see documentation for valid thumbnail size parameter name and format.");

            const int maxIds = 200;
            var parsed = ParseAvatarHeadshotUserIds(userIds, maxIds);

            var result = (await services.thumbnails.GetUserHeadshots(parsed)).ToList();
            return new RobloxCollection<ThumbnailEntry>
            {
                data = result,
            };
        }

        [HttpGet("avatar")]
        public async Task<RobloxCollection<ThumbnailEntry>> GetUserThumbnails(string userIds)
        {
            var parsed = userIds.Split(",").Select(long.Parse).Distinct().ToList();
            if (parsed.Count is > 200 or < 0) throw new BadRequestException();
            var result = await services.thumbnails.GetUserThumbnails(parsed);
            return new RobloxCollection<ThumbnailEntry>
            {
                data = result,
            };
        }

        [HttpGet("outfits")]
        public async Task<RobloxCollection<ThumbnailEntry>> GetUserOutfitThumbnails(string userOutfitIds)
        {
            var parsed = userOutfitIds.Split(",").Select(long.Parse).Distinct().ToList();
            if (parsed.Count is > 200 or < 0) throw new BadRequestException();
            var result = await services.thumbnails.GetUserOutfitThumbnails(parsed);

            return new()
            {
                data = result,
            };
        }

        private static List<long> ParseAvatarHeadshotUserIds(string userIds, int maxCount)
        {
            if (string.IsNullOrWhiteSpace(userIds))
                throw new BadRequestException(4, "The requested Ids are invalid, of an invalid type or missing.");

            var parts = userIds.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                throw new BadRequestException(4, "The requested Ids are invalid, of an invalid type or missing.");

            var ids = new List<long>(parts.Length);
            foreach (var p in parts)
            {
                if (!long.TryParse(p, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var id))
                    throw new BadRequestException(4, "The requested Ids are invalid, of an invalid type or missing.");
                ids.Add(id);
            }

            var distinct = ids.Distinct().ToList();
            if (distinct.Count > maxCount)
                throw new BadRequestException(1, "There are too many requested Ids.");

            return distinct;
        }

        private static readonly HashSet<string> AvatarHeadshotSizes = new(StringComparer.Ordinal)
        {
            "48x48", "50x50", "60x60", "75x75", "100x100", "110x110", "150x150", "180x180",
            "352x352", "420x420", "720x720",
        };

        private static readonly HashSet<string> AvatarHeadshotFormats = new(StringComparer.OrdinalIgnoreCase)
        {
            "Png", "Jpeg", "Webp",
        };
    }
}