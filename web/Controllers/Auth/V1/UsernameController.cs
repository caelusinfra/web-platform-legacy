using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Aisaka.WebCore.Exceptions;
using Aisaka.Services;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.WebsiteModels.Authentication;

namespace Aisaka.Web.Controllers.Auth
{
    [ApiController]
    [Route("/v1")]
    [Host("auth.caelus.lol")]
    public class UsernameControllerV1 : ControllerBase
    {
        [HttpGet("usernames/validate")]
        public async Task<NameChangeAvailableResponse> ValidateUsername([Required, FromQuery] string username, [Required, FromQuery] string context)
        {
            if (context == "UsernameChange" && userSession != null)
            {
                var available = await services.users.IsNameAvailableForNameChange(userSession.userId, username);
                if (!available)
                {
                    return new NameChangeAvailableResponse(1, "Username is already in use");
                }
            }
            else
            {
                var available = await services.users.IsNameAvailableForSignup(username);
                if (!available)
                {
                    return new NameChangeAvailableResponse(1, "Username is already in use");
                }
            }

            return new NameChangeAvailableResponse(0, "Username is valid");
        }

        [HttpPost("username")]
        public async Task ChangeUsername([Required, FromBody] NameChangeRequest req)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.ChangeUsernameEnabled);
            // pass first
            var passwordOk = await services.users.VerifyPassword(userSession.userId, req.password);
            if (!passwordOk)
            {
                throw new ForbiddenException(3, "Your password is incorrect");
            }
            // name
            var nameOk = await services.users.IsUsernameValid(req.username);
            if (!nameOk)
                throw new BadRequestException(14, "This username is not valid");
            var nameAvailable = await services.users.IsNameAvailableForNameChange(userSession.userId, req.username);
            if (!nameAvailable)
                throw new BadRequestException(10, "This username is already in use");
            var previous = await services.users.GetPreviousUsernames(userSession.userId);
            if (previous.Count(c => c.createdAt >= DateTime.UtcNow.Subtract(TimeSpan.FromHours(1))) >= 1)
                throw new TooManyRequestsException(0, "Too many attempts");
            // charge user, then change name
            await services.users.ChangeUsername(userSession.userId, req.username, userSession.username);
            userSession.username = req.username;
            // purge session cache so user doesnt get confused
            using var sessionCache = Aisaka.Services.ServiceProvider.GetOrCreate<UserSessionsCache>();
            sessionCache.Remove(userSession.sessionId);
        }
    }
}