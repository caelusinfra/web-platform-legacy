using Microsoft.AspNetCore.Mvc;
using Aisaka.Logging;
using Aisaka.WebCore.Middleware;

namespace Aisaka.Web.Controllers
{
    [ApiController]
    [Route("/")]
    [Host("apis.caelus.lol")]
    public class StudioControllerV1 : ControllerBase
    {
        // this entire controller is only for 2023 studio iirc

        [HttpGet("studio-login/v1/login")]
        public async Task<dynamic> Login()
        {
            if (userSession == null)
                return StatusCode(401, new { errors = new[] { new { code = 0, message = "Unauthorized" } } });

            var username = userSession.username;
            var userId = userSession.userId;

            await CreateSessionAndSetCookie(userId);

            return new
            {
                user = new
                {
                    UserId = userId,
                    Username = username,
                    AgeBracket = 0,
                    Roles = Array.Empty<string>(),
					// this should not be hardcoded, maybe return something along the lines of "{discordId}@discord" if not the users real email
                    Email = new { value = $"support@{Aisaka.Configuration.ReallyBasedUrl}", isVerified = true },
					// this should also not be hardcoded
                    IsBanned = false,
                    DisplayName = username,
                },
                userAgreements = Array.Empty<object>(),
            };
        }

        [HttpGet("studio-open-place/v1/openplace")]
        public async Task<dynamic> OpenPlace([FromQuery] long placeId)
        {
            if (userSession == null)
                return StatusCode(401, new { errors = new[] { new { code = 0, message = "Unauthorized" } } });

            long universeId;
            try
            {
                universeId = await services.games.GetUniverseId(placeId);
            }
            catch
            {
                return NotFound(new { errors = new[] { new { code = 0, message = "Place not found" } } });
            }

            var universes = await services.games.MultiGetUniverseInfo([universeId]);
            var universe = universes.FirstOrDefault();
            if (universe == null)
                return NotFound(new { errors = new[] { new { code = 0, message = "Universe not found" } } });

            return new
            {
                universe = new
                {
                    Id = universe.id,
                    RootPlaceId = universe.rootPlaceId,
                    Name = universe.name,
                    Description = universe.description,
                    IsArchived = false,
                    CreatorType = universe.creatorType.ToString(),
                    CreatorTargetId = universe.creatorId,
                    // again, to be unhardcoded once we let players have private places.
                    PrivacyType = "Public",
                    Created = universe.created,
                    Updated = universe.updated,
                },
                // same with this
                teamCreateEnabled = false,
                place = new
                {
                    Creator = new
                    {
                        CreatorType = universe.creatorType.ToString(),
                        CreatorTargetId = universe.creatorId,
                    },
                },
            };
        }

        private async Task CreateSessionAndSetCookie(long userId)
        {
            var sess = await services.users.CreateSession(userId);
            var sessionCookie = SessionMiddleware.CreateJwt(new JwtEntry()
            {
                sessionId = sess,
                createdAt = DateTimeOffset.Now.ToUnixTimeSeconds(),
                userId = userId,
            });

            var cookieOptions = new CookieOptions()
            {
                Secure = true,
                Expires = DateTimeOffset.Now.Add(TimeSpan.FromDays(364)),
                IsEssential = true,
                HttpOnly = true,
                Path = "/",
                Domain = ".caelus.lol",
                SameSite = SameSiteMode.None,
            };

            try
            {
                if (!string.IsNullOrWhiteSpace(Configuration.BaseUrl))
                {
                    var uri = new Uri(Configuration.BaseUrl);
                    var host = uri.Host;
                    if (!host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
                    {
                        cookieOptions.Domain = host.StartsWith("www.", StringComparison.OrdinalIgnoreCase)
                            ? "." + host[4..]
                            : "." + host;
                    }
                }
            }
            catch (Exception e)
            {
                Writer.Info(LogGroup.UserSessions, "Failed to derive cookie domain: {0}", e.Message);
            }

            HttpContext.Response.Cookies.Append(SessionMiddleware.CookieName, sessionCookie, cookieOptions);
        }
    }
}