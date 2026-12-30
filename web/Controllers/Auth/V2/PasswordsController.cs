using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services.Exceptions;
using Aisaka.Web.WebsiteModels.Authentication;
using BadRequestException = Aisaka.WebCore.Exceptions.BadRequestException;

namespace Aisaka.Web.Controllers.Auth
{
    [ApiController]
    [Route("/v2")]
    [Host("auth.caelus.lol")]
    public class PasswordsControllerV2 : ControllerBase
    {
        [HttpGet("passwords/current-status")]
        public dynamic GetPasswordStatus()
        {
            return new
            {
                valid = true,
            };
        }

        [HttpPost("user/passwords/change")]
        public async Task ChangePassword([Required, FromBody] ChangePasswordRequest request)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.ChangePasswordEnabled);
            var passwordOk = services.users.IsPasswordValid(request.newPassword);
            if (!passwordOk)
            {
                throw new BadRequestException(0, "Invalid password");
            }
            // Pass cooldown check
            if (!await services.cooldown.TryCooldownCheck("change password " + safeUserSession.userId,
                    TimeSpan.FromMinutes(1)))
                throw new RobloxException(429, 0, "TooManyRequests");
            // Verify password
            var correctPass = await services.users.VerifyPassword(safeUserSession.userId, request.currentPassword);
            if (!correctPass)
            {
                throw new BadRequestException(8, "Password does not match");
            }
            // We can update the user's password now
            await services.users.UpdatePassword(safeUserSession.userId, request.newPassword);
        }
    }
}