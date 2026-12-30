using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Aisaka.WebCore.Exceptions;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services.Exceptions;
using Aisaka.Web.WebsiteModels.Authentication;
using Middleware = Aisaka.WebCore.Middleware;

namespace Aisaka.Web.Controllers.Auth
{
    [ApiController]
    [Route("/v1/login")]
    [Host("auth.caelus.lol")]
    public class LoginControllerV1 : ControllerBase
    {
        private async Task<dynamic> CreateSessionAndSetCookie(long userId)
        {
            var sess = await services.users.CreateSession(userId);
            var sessionCookie = Middleware.SessionMiddleware.CreateJwt(new Middleware.JwtEntry()
            {
                sessionId = sess,
                createdAt = DateTimeOffset.Now.ToUnixTimeSeconds(),
                userId = userId,
            });
            HttpContext.Response.Cookies.Append(Middleware.SessionMiddleware.CookieName, sessionCookie, new CookieOptions()
            {
                Domain = $".{Aisaka.Configuration.ReallyBasedUrl}",
                Expires = DateTimeOffset.Now.Add(TimeSpan.FromDays(364)),
                IsEssential = true,
                Path = "/",
                SameSite = SameSiteMode.Lax,
                // these 2 are for testing, unsure if they will work
                HttpOnly = true,
                Secure = true
            });
            return sessionCookie;
        }

        [HttpPost]
        public async Task<dynamic> LoginV1()
        {
            FeatureFlags.FeatureCheck(FeatureFlag.LoginEnabled);

            string username = null;
            string password = null;

            if (Request.HasFormContentType)
            {
                username = Request.Form["cvalue"];
                if (string.IsNullOrWhiteSpace(username))
                    username = Request.Form["username"];
                password = Request.Form["password"];
            }
            else
            {
                using var reader = new StreamReader(Request.Body);
                var rawBody = await reader.ReadToEndAsync();
                if (!string.IsNullOrEmpty(rawBody))
                {
                    var loginRequest = JsonConvert.DeserializeObject<LoginRequest>(rawBody);
                    username = loginRequest?.cvalue ?? loginRequest?.username;
                    password = loginRequest?.password;
                }
            }

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                throw new BadRequestException(8, "Username or password is missing.");

            long userId;
            try
            {
                userId = await services.users.GetUserIdFromUsername(username);
            }
            catch (RecordNotFoundException)
            {
                throw new ForbiddenException(1, "Incorrect username or password. Please try again.");
            }

            var passwordOk = await services.users.VerifyPassword(userId, password);
            if (!passwordOk)
                throw new ForbiddenException(1, "Incorrect username or password. Please try again.");

            await CreateSessionAndSetCookie(userId);

            return new
            {
                user = new
                {
                    id = userId,
                    name = username,
                    displayName = username
                },
                isBanned = false
            };
        }
    }
}
