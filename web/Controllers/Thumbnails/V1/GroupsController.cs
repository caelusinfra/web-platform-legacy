using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Thumbnails;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;

namespace Aisaka.Web.Controllers.Thumbnails
{
    [ApiController]
    [Route("/v1/groups")]
    [Host("thumbnails.caelus.lol")]
    public class GroupsControllerV1 : ControllerBase
    {
        [HttpGet("icons")]
        public async Task<RobloxCollection<ThumbnailEntry>> GetGroupIcons(string groupIds)
        {
            var parsed = groupIds.Split(",").Select(long.Parse).Distinct().ToList();
            if (parsed.Count is > 200 or < 0) throw new BadRequestException();
            var result = await services.thumbnails.GetGroupIcons(parsed);
            return new()
            {
                data = result,
            };
        }
    }
}