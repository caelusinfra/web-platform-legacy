using Microsoft.AspNetCore.Mvc;
using Aisaka.Services;
using Middleware = Aisaka.WebCore.Middleware;

namespace Aisaka.Web.Controllers.Auth
{
    [ApiController]
    [Route("/v2")]
    [Host("auth.caelus.lol")]
    public class LogoutControllerV2 : ControllerBase
    {
        [HttpPost("logout")]
        public async Task Logout()
        {
            await services.users.DeleteSession(safeUserSession.sessionId);
            using var sessCache = Services.ServiceProvider.GetOrCreate<UserSessionsCache>();
            sessCache.Remove(safeUserSession.sessionId);
            HttpContext.Response.Cookies.Delete(Middleware.SessionMiddleware.CookieName);
        }

        [HttpPost("logoutfromallsessionsandreauthenticate")]
        public async Task LogoutFromAllSessionsAndReAuthenticate()
        {
            // We don't actually re authenticate (for security).
            await services.users.ExpireAllSessions(safeUserSession.userId);
            // remove current session immediately
            using var sessCache = Services.ServiceProvider.GetOrCreate<UserSessionsCache>();
            sessCache.Remove(safeUserSession.sessionId);
        }
    }
}