using Microsoft.AspNetCore.Mvc;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.Discord;

namespace Aisaka.Web.Controllers.Apis
{
    [ApiController]
    [Route("/v1/discord")]
    [Host("apis.caelus.lol")]
    public class DiscordControllerV1 : ControllerBase
    {
        private class TokenRes
		{
			public string access_token { get; set; }
			public string token_type { get; set; }
			public int Expires_in { get; set; }
			public string refresh_token { get; set; }
			public string scope { get; set; }
		}

		private class DiscordUser
		{
			public string id { get; set; }
			public string username { get; set; }
			public string discriminator { get; set; }
			public string avatar { get; set; }
		}

        private static readonly HttpClient discordHttp = new();

        private string DiscordCacheKey(string signupKey) => $"discord_user_verification:{signupKey}";

        private const string OAuthStateCookieName = "discord_oauth_state";

        private CookieOptions StateCookieOptions(bool forDelete = false) => new CookieOptions
        {
            Secure = true,
            HttpOnly = true,
            IsEssential = true,
            Path = "/",
            Domain = Configuration.BaseUrl.Replace("https://www.", "."),
            SameSite = SameSiteMode.Lax,
            Expires = forDelete ? DateTimeOffset.UnixEpoch : DateTimeOffset.Now.AddMinutes(10),
        };

        private bool ValidateAndConsumeOAuthState()
        {
            var fromCookie = Request.Cookies[OAuthStateCookieName];
            var fromQuery = Request.Query["state"].ToString();
            Response.Cookies.Delete(OAuthStateCookieName, StateCookieOptions(forDelete: true));
            return !string.IsNullOrEmpty(fromCookie) && fromCookie == fromQuery;
        }

        [HttpGet("url")]
        public async Task<IActionResult> DiscordUrl([FromQuery] string type = "verify")
		{
            // whatever bro
			if (!FeatureFlags.IsEnabled(FeatureFlag.DiscordLinkEnabled))
			{
				return BadRequest("Discord linking is currently disabled.");
			}

			var id = DiscordConfiguration.DiscordClientID;
			var redirect = type == "link" ? $"https://apis.{Aisaka.Configuration.ReallyBasedUrl}/v1/discord/link-callback" : DiscordConfiguration.DiscordRedirect;
			var scope = Uri.EscapeDataString("identify guilds.join");

			var state = Guid.NewGuid().ToString("N");
			Response.Cookies.Append(OAuthStateCookieName, state, StateCookieOptions());

			return new RedirectResult(
				$"https://discord.com/api/oauth2/authorize?client_id={id}&redirect_uri={redirect}&response_type=code&scope={scope}&state={state}"
			);
		}

        [HttpGet("status")]
        public async Task<IActionResult> DiscordStatus()
        {
            var isLinked = await services.users.GetDiscordIdByUserId(safeUserSession.userId);
            if (isLinked != 0)
            {
                return Ok(new { success = true, data = new { linked = true, discordId = isLinked.ToString() } });
            }
            return Ok(new { success = true, data = new { linked = false } });
        }

        [HttpGet("link-callback")]
        public async Task<IActionResult> LinkDiscordCallback([FromQuery] string code)
        {
            if (userSession == null)
                return Redirect($"{Configuration.BaseUrl}/auth/login");
            
            try
            {
                if (!ValidateAndConsumeOAuthState())
                {
                    return BadRequest("Your session could not be verified. Please try again later.");
                }

                if (await services.users.GetDiscordIdByUserId(userSession.userId) != 0)
                {
                    return BadRequest($"Your Aisaka account '{userSession.username}' is already linked to a Discord account.");
                }

                if (Request.Query.ContainsKey("error"))
				{
					return Redirect($"{Configuration.BaseUrl}/my/account");
				}

                string clientId = DiscordConfiguration.DiscordClientID;
				string clientSecret = DiscordConfiguration.DiscordClientSecret;
				string redirectUrl = $"https://apis.{Aisaka.Configuration.ReallyBasedUrl}/v1/discord/link-callback";

				var parameters = new Dictionary<string, string>
				{
					{"client_id", clientId},
					{"client_secret", clientSecret},
					{"grant_type", "authorization_code"},
					{"code", code},
					{"redirect_uri", redirectUrl}
				};

                var response = await discordHttp.PostAsync("https://discord.com/api/oauth2/token",
					new FormUrlEncodedContent(parameters));
				
				if (!response.IsSuccessStatusCode)
				{
					return BadRequest("Discord linking failed, please try again later. If that doesn't work, create a ticket in the Discord.");
				}

                TokenRes discordToken = await response.Content.ReadFromJsonAsync<TokenRes>();
                using var meRequest = new HttpRequestMessage(HttpMethod.Get, "https://discord.com/api/users/@me");
                meRequest.Headers.Authorization =
					new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", discordToken.access_token);

                HttpResponseMessage userResponse = await discordHttp.SendAsync(meRequest);
				if (!userResponse.IsSuccessStatusCode)
				{
					return BadRequest("Discord linking failed, please try again later. If that doesn't work, create a ticket in the Discord.");
				}

				DiscordUser userInfo = await userResponse.Content.ReadFromJsonAsync<DiscordUser>();
				if (userInfo == null || !long.TryParse(userInfo.id, out var discordId))
				{
					return BadRequest("Discord linking failed, please try again later.");
				}

                await using var discordLock = await Aisaka.Services.Cache.redLock.CreateLockAsync(
                    "DiscordLinkV1:" + discordId, TimeSpan.FromSeconds(30));
                if (!discordLock.IsAcquired)
                {
                    return BadRequest("Please try again in a moment.");
                }

                if (await services.users.IsDiscordUsed(discordId))
                {
                    return BadRequest("This Discord account is already linked to another Aisaka account.");
                }

                if (!await services.users.LinkDiscord(userSession.userId, discordId))
                {
                    return BadRequest("This Discord account is already linked to another Aisaka account.");
                }

                await GuildJoin.TryAddToGuild(discordToken.access_token, discordId);
                return Redirect($"{Configuration.BaseUrl}/my/account");
            }
            catch (Exception ex)
            {
                Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.Discord, $"Discord link callback error: {ex}");
                return BadRequest();
            }
        }

        [HttpGet("verify-signup")]
        public async Task<IActionResult> VerifySignup()
        {
            if (userSession != null)
            {
                return Redirect($"{Configuration.BaseUrl}/home");
            }

            string signupKey = Request.Cookies["discord_verification_token"];
            if (string.IsNullOrEmpty(signupKey))
                return BadRequest(new { success = false, message = "Verification token missing." });
            
            var raw = await Services.Cache.distributed.StringGetAsync(DiscordCacheKey(signupKey));
            if (raw == null)
            {
                return BadRequest(new { success = false, message = "Invalid or expired verification token." });
            }

            var doc = System.Text.Json.JsonDocument.Parse(raw);
            return Ok(new { success = true, discordUserId = long.Parse(doc.RootElement.GetProperty("id").GetString()!) });
        }

        [HttpGet("callback")]
        public async Task<IActionResult> DiscordCallback([FromQuery] string code)
        {
            if (userSession != null)
            {
                // go kys
                return Redirect($"{Configuration.BaseUrl}/home");
            }

            if (string.IsNullOrEmpty(code))
            {
                return BadRequest(new { success = false, message = "Invalid authorization code." });
            }

            if (Request.Query.ContainsKey("error"))
            {
                return Redirect($"{Configuration.BaseUrl}/");
            }

            try
            {
				if (Request.Cookies["discord_verification_token"] != null)
				{
					return Redirect($"{Configuration.BaseUrl}/");
				}

                if (!ValidateAndConsumeOAuthState())
                {
                    return BadRequest(new { success = false, message = "Your session could not be verified. Please try again later." });
                }

                string clientId = DiscordConfiguration.DiscordClientID;
				string clientSecret = DiscordConfiguration.DiscordClientSecret;
				string redirectUrl = DiscordConfiguration.DiscordRedirect;

				var parameters = new Dictionary<string, string>
				{
					{"client_id", clientId},
					{"client_secret", clientSecret},
					{"grant_type", "authorization_code"},
					{"code", code},
					{"redirect_uri", redirectUrl}
				};

                var response = await discordHttp.PostAsync("https://discord.com/api/oauth2/token",
					new FormUrlEncodedContent(parameters));
				
				if (!response.IsSuccessStatusCode)
				{
					return BadRequest(new { success = false, message = "Discord linking failed, please try again later. If that doesn't work, create an ticket in the Discord." });
				}

                TokenRes discordToken = await response.Content.ReadFromJsonAsync<TokenRes>();
                using var meRequest = new HttpRequestMessage(HttpMethod.Get, "https://discord.com/api/users/@me");
                meRequest.Headers.Authorization =
					new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", discordToken.access_token);

                HttpResponseMessage userResponse = await discordHttp.SendAsync(meRequest);
				if (!userResponse.IsSuccessStatusCode)
				{
					return BadRequest(new { success = false, message = "Discord linking failed, please try again later. If that doesn't work, create an ticket in the Discord." });
				}

				DiscordUser userInfo = await userResponse.Content.ReadFromJsonAsync<DiscordUser>();
				if (userInfo == null || !long.TryParse(userInfo.id, out var discordId))
				{
					return BadRequest(new { success = false, message = "Discord linking failed, please try again later." });
				}

                if (await services.users.IsDiscordUsed(discordId))
                {
                    return Redirect($"{Aisaka.Configuration.BaseUrl}/auth/login?err=linked");
                }

                string signupKey = Guid.NewGuid().ToString();
                var payload = System.Text.Json.JsonSerializer.Serialize(new { id = userInfo.id, username = userInfo.username, access_token = discordToken.access_token });
                await Services.Cache.distributed.StringSetAsync(DiscordCacheKey(signupKey), payload, TimeSpan.FromMinutes(30));
                Response.Cookies.Append("discord_verification_token", signupKey, new CookieOptions()
                {
                    Secure = true,
                    HttpOnly = true,
                    Expires = DateTimeOffset.Now.Add(TimeSpan.FromMinutes(30)),
                    IsEssential = true,
                    Path = "/",
                    Domain = Configuration.BaseUrl.Replace("https://www.", "."),
                    SameSite = SameSiteMode.Lax,
                });
                return Redirect($"{Aisaka.Configuration.BaseUrl}/auth/signup");
            }
            catch (Exception ex)
            {
                Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.Discord, $"Discord callback error: {ex}");
                return BadRequest(new { success = false, message = "An error occurred." });
            }
        }

        
    }
}