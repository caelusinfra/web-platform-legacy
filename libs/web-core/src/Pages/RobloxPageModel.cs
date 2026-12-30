using Microsoft.AspNetCore.Mvc.RazorPages;
using Aisaka.Models.Sessions;
using Aisaka.WebCore.Controllers;
using Middleware = Aisaka.WebCore.Middleware;

namespace Aisaka.WebCore.Pages;

public class RobloxPageModel : PageModel
{
    protected ControllerServices services { get; } = new();
    public Aisaka.Models.Sessions.UserSession? userSession
    {
        get
        {
            var dict = HttpContext.Items;
            if (dict.ContainsKey(Aisaka.WebCore.Middleware.SessionMiddleware.CookieName))
                return (UserSession?)dict[Middleware.SessionMiddleware.CookieName];

            return null;
        }
    }

    public bool isAuthenticated => userSession != null;
    protected string rawIpAddress => Aisaka.WebCore.Controllers.ControllerBase.GetRequesterIpRaw(HttpContext);
    protected string hashedIp => Aisaka.WebCore.Controllers.ControllerBase.GetIP(rawIpAddress);

    protected string GetIpHashWithSalt(string salt)
    {
        return Aisaka.WebCore.Controllers.ControllerBase.GetIP(rawIpAddress, salt);
    }
    public string nonce { get; set; }
}