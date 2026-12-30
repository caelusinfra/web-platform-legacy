using Microsoft.AspNetCore.Mvc;
using Middleware = Aisaka.WebCore.Middleware;

namespace Aisaka.Web.Controllers.Auth
{
    [ApiController]
    [Route("/v1")]
    [Host("auth.caelus.lol")]
    public class AuthenticationControllerV1 : ControllerBase
    { 
        // literally all just stubs who cares

        [HttpPost("authentication-ticket/redeem")]
        public async Task<IActionResult> RedeemAuthenticationTicket([FromBody] Dictionary<string, string> body)
        {
            if (!body.TryGetValue("authenticationTicket", out var authenticationTicket) || 
                string.IsNullOrEmpty(authenticationTicket))
            {
                return BadRequest(new { error = "Authentication ticket is required" });
            }
        
            var details = services.gameServer.DecodeTicket(authenticationTicket);
        
            var sess = await services.users.CreateSession(details.userId);
            var sessionCookie = Middleware.SessionMiddleware.CreateJwt(new Middleware.JwtEntry()
            {
                sessionId = sess,
                createdAt = DateTimeOffset.Now.ToUnixTimeSeconds(),
                userId = details.userId,
            });
        
            HttpContext.Response.Cookies.Append(
                Middleware.SessionMiddleware.CookieName, 
                sessionCookie, 
                new CookieOptions()
                {
                    Expires = DateTimeOffset.Now.Add(TimeSpan.FromDays(364)),
                    IsEssential = true,
                    Path = "/",
                    Domain = Configuration.BaseUrl.Replace("https://www.", "."),
                    SameSite = SameSiteMode.Lax,
                    Secure = true,
                    HttpOnly = true
                });
        
            return Ok(new { });
        }

        [HttpGet("security-prompt-parameters")]
        public dynamic GetSecurityPromptParams()
        {
            return new
            {
                clearLocalPreferences = false,
                promptType = (int?)null,
                viewType = (int?)null,
                dismissOption = (int?)null,
            };
        }

        [HttpGet("social/connected-providers")]
        public dynamic GetSocialProviders()
        {
            return new
            {
                providers = new List<int>(),
            };
        }

        [HttpGet("xbox/connection")]
        public dynamic GetXboxConnection()
        {
            return new
            {
                hasConnectedXboxAccount = false,
            };
        }

        [HttpGet("account/pin")]
        public dynamic GetAccountPin()
        {
            return new
            {
                isEnabled = false,
                unlockedUntil = (int?)null,
            };
        }
    }
}
