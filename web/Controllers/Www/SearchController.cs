using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/search")]
    [Host("www.caelus.lol")]
    public class SearchController : ControllerBase
    {
        [HttpGet("users/results"), EnableRateLimiting(Aisaka.WebCore.Middleware.RateLimitPolicies.Strict)]
        public async Task<dynamic> SearchUsersJson(string? keyword = null, int offset = 0, int limit = 10)
        {
            if (limit is > 100 or < 1)
                limit = 10;
            if ((offset / limit) > 1000)
                offset = 0;

            var result = (await services.users.SearchUsers(keyword, limit, offset)).ToArray();
            if (result.Length == 0)
                return new
                {
                    Keyword = keyword,
                    StartIndex = offset,
                    MaxRows = limit,
                    TotalResults = 0,
                    UserSearchResults = Array.Empty<int>(),
                };
            // No DB pagination yet, it's just too expensive to be worth it right now
            var userInfo = await services.users.MultiGetUsersById(result.Skip(offset).Take(limit).Select(c => c.userId));
            return new
            {
                Keyword = keyword,
                StartIndex = offset,
                MaxRows = limit,
                TotalResults = result.Length,
                UserSearchResults = userInfo.Select(c => new
                {
                    UserId = c.id,
                    Name = c.name,
                    DisplayName = c.displayName,
                    Blurb = "",
                    PreviousUserNamesCsv = "",
                    IsOnline = false,
                    LastLocation = (string?) null,
                    UserProfilePageUrl = "/users/" + c.id + "/profile",
                    LastSeenDate = (string?) null,
                    PrimaryGroup = "",
                    PrimaryGroupUrl = "",
                }),
            };
        }
    }
}