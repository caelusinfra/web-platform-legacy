using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models.Users;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services.Exceptions;
using Aisaka.Web.WebsiteModels;
using Aisaka.Web.WebsiteModels.Authentication;
using BadRequestException = Aisaka.WebCore.Exceptions.BadRequestException;
using Middleware = Aisaka.WebCore.Middleware;

namespace Aisaka.Web.Controllers.Auth
{
    [ApiController]
    [Route("/v2")]
    [Host("auth.caelus.lol")]
    public class LoginControllerV2 : ControllerBase
    {
        private async Task CreateSessionAndSetCookie(long userId)
        {
            var sess = await services.users.CreateSession(userId);
            var sessionCookie = Middleware.SessionMiddleware.CreateJwt(new Middleware.JwtEntry()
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
                Domain = $".{Aisaka.Configuration.ReallyBasedUrl}",
                SameSite = SameSiteMode.Lax,
            };

            try
            {
                if (!string.IsNullOrWhiteSpace(Configuration.BaseUrl))
                {
                    var uri = new Uri(Configuration.BaseUrl);
                    var host = uri.Host;
                    if (!host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
                    {
                        if (host.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
                            cookieOptions.Domain = "." + host.Substring(4);
                        else
                            cookieOptions.Domain = "." + host;
                    }
                }
            }
            catch
            {
            }

            HttpContext.Response.Cookies.Append(Middleware.SessionMiddleware.CookieName, sessionCookie, cookieOptions);
        }

        [HttpPost("login")]
        public async Task<dynamic> Login()
        {
            FeatureFlags.FeatureCheck(FeatureFlag.LoginEnabled);

            var ip = GetIP();
            if (!await services.cooldown.TryIncrementBucketCooldown("login:ip:" + ip, 20, TimeSpan.FromMinutes(5), incrementOnFailure: true))
                throw new RobloxException(429, 0, "Too many attempts. Try again later.");

            string requestBody = await GetRequestBody();
            string? username = "";
            string? password = "";
            if (string.IsNullOrEmpty(requestBody))
                throw new BadRequestException(8, "Empty request body.");

            try
            {
                var loginRequest = JsonConvert.DeserializeObject<LoginRequest>(requestBody);
                username = loginRequest?.username ?? loginRequest?.cvalue;
                password = loginRequest?.password;
            }
            catch (Exception)
            {
                throw new BadRequestException(8, "Malformed request body.");
            }

            if (!string.IsNullOrEmpty(username) &&
                !await services.cooldown.TryIncrementBucketCooldown("login:uname:" + username.ToLowerInvariant(), 8, TimeSpan.FromMinutes(15), incrementOnFailure: true))
                throw new RobloxException(429, 0, "Too many attempts. Try again later.");

            long userId;
            try
            {
                userId = await services.users.GetUserIdFromUsername(username);
            }
            catch (RecordNotFoundException)
            {
                throw new ForbiddenException(1, "Incorrect username or password. Please try again");
            }

            var passwordOk = await services.users.VerifyPassword(userId, password);
            if (!passwordOk)
            {
                throw new ForbiddenException(1, "Incorrect username or password. Please try again");
            }

            await CreateSessionAndSetCookie(userId);
            return new
            {
                // TODO: is there any reason why this is hard coded
                membershipType = 5,
                username,
                name = username,
                isUnder13 = false,
                countryCode = "US",
                userId = userId,
                id = userId,
                displayName = username,
                user = new
                {
                    id = userId,
                    name = username,
                    displayName = username
                },
                isBanned = false
            };
        }

        [HttpPost("signup")]
        public async Task<SignupResponse> Signup([Required] SignUpRequest request)
        {
            throw new RobloxException(503, 0, "Service temporarily unavailable");

            if (FeatureFlags.IsDisabled(FeatureFlag.SignupEnabled))
            {
                Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.SignUp, "Sign up rejected due to fflag");
                throw new RobloxException(503, 0, "Sign ups are currently closed.");
            }

            var ip = GetIP();
            if (!await services.cooldown.TryCooldownCheck("signup:step1:" + ip, TimeSpan.FromSeconds(5)))
                throw new RobloxException(429, 0, "Too many attempts. Try again in about 5 seconds.");

            if (string.IsNullOrEmpty(request.username))
                throw new BadRequestException(5, "Invalid Username");

            await using var redLock = await Aisaka.Services.Cache.redLock.CreateLockAsync(
                "SignUpV1:" + request.username.ToLowerInvariant(), TimeSpan.FromMinutes(1));
            if (!redLock.IsAcquired)
                throw new RobloxException(429, 0, "There was a recent attempt to sign up with this username. Try again in a minute.");

            var usernameValid = await services.users.IsUsernameValid(request.username);
            if (!usernameValid)
                throw new BadRequestException(5, "Invalid Username");

            var nameAvailable = await services.users.IsNameAvailableForSignup(request.username);
            if (!nameAvailable)
                throw new ForbiddenException(6, "Username is already taken");

            var passwordValid = services.users.IsPasswordValid(request.password);
            if (!passwordValid)
                throw new ForbiddenException(9, "Password is too simple");

            if (!await services.users.ShouldAllowCreation(ip))
                throw new RobloxException(503, 0, "Registration is not available at this time. Try again in a few hours.");

            var signupFinalKey = "signup:step2:" + ip;
            if (!await services.cooldown.TryCooldownCheck(signupFinalKey, TimeSpan.FromMinutes(5)))
                throw new RobloxException(429, 0, "Too many attempts. Try again in about 5 minutes.");

            var gender = Enum.TryParse<Gender>(request.gender, true, out var parsedGender) ? parsedGender : Gender.Unknown;

            Aisaka.Dto.Users.UserId createdUser;
            try
            {
                createdUser = await services.users.CreateUser(request.username, request.password, gender);
            }
            catch (Exception)
            {
                await services.cooldown.ResetCooldown(signupFinalKey);
                throw;
            }

            await CreateSessionAndSetCookie(createdUser.userId);

            if (FeatureFlags.IsEnabled(FeatureFlag.CreatePlaceSelfService))
            {
                var asset = await services.assets.CreatePlace(createdUser.userId, Aisaka.Models.Assets.CreatorType.User, createdUser.userId);
                await services.games.CreateUniverse(asset.placeId);
            }

            return new SignupResponse()
            {
                userId = createdUser.userId,
            };
        }
    }
}