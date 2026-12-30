using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Web.WebsiteModels;

namespace Aisaka.Web.Controllers.AccountSettings
{
    [ApiController]
    [Route("/v1/themes")]
    [Host("accountsettings.caelus.lol")]
    public class ThemesControllerV1 : ControllerBase
    {
        [HttpGet("types")]
        public dynamic GetThemes()
        {
            return new
            {
                data = Enum.GetNames<Models.Users.ThemeTypes>(),
            };
        }

        [HttpGet("user")]
        public async Task<dynamic> GetUserTheme()
        {
            var theme = await services.accountInformation.GetUserTheme(safeUserSession.userId);
            return new
            {
                themeType = theme,
            };
        }

        [HttpGet("user/{userId}")]
        public async Task<dynamic> GetTheme(long userId)
        {
            return new
            {
                // TODO: unhardcode this once we store user theme choice in db
                themeType = "Dark",
            };
        }

        [HttpPatch("user")]
        public async Task SetUserTheme([Required, FromBody] SetThemeRequest request)
        {
            await services.accountInformation.SetUserTheme(safeUserSession.userId, request.themeType);
        }
    }
}