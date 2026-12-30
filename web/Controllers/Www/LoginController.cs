using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Middleware = Aisaka.WebCore.Middleware;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/login")]
    [Host("www.caelus.lol")]
    public class LoginController : ControllerBase
    {
        [HttpPost("RequestAuth.ashx")]
        [HttpGet("RequestAuth.ashx")]
        public async Task<dynamic> RequestAuth()
        {
            if (userSession == null)
                return Unauthorized("User is not authorized.");
            var AuthTicket = services.gameServer.CreateTicket(userSession.userId, -1);
            return $"{Configuration.BaseUrl}/Login/Negotiate.ashx?suggest={AuthTicket}";
        }

        [HttpGet("negotiate.ashx"), HttpPost("negotiate.ashx"), HttpGet("negotiateasync.ashx")]
        public async Task Negotiate([Required, FromQuery] string suggest)
        {
            var details = services.gameServer.DecodeTicket(suggest);

            var sess = await services.users.CreateSession(details.userId);
            var sessionCookie = Middleware.SessionMiddleware.CreateJwt(new Middleware.JwtEntry()
            {
                sessionId = sess,
                createdAt = DateTimeOffset.Now.ToUnixTimeSeconds(),
                userId = details.userId,
            });
            HttpContext.Response.Cookies.Append(Middleware.SessionMiddleware.CookieName, sessionCookie, new CookieOptions()
            {
                Expires = DateTimeOffset.Now.Add(TimeSpan.FromDays(364)),
                IsEssential = true,
                Path = "/",
                Domain = Configuration.BaseUrl.Replace("https://www.", "."),
                SameSite = SameSiteMode.Lax,
                // these are for testing
                Secure = true,
                HttpOnly = true
            });
        }
    }
}