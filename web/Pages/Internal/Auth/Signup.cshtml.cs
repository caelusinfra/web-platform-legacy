using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Aisaka.WebCore.Exceptions;
using Aisaka.Exceptions.Services.Users;
using Aisaka.Libraries.Captcha;
using Aisaka.Services.Exceptions;
using Aisaka.Logging;
using Aisaka.Models.Assets;
using Aisaka.Models.Users;
using Aisaka.Services;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.Controllers;
using Aisaka.Web.Discord;
using Middleware = Aisaka.WebCore.Middleware;
using Aisaka.WebCore.Pages;

namespace Aisaka.Web.Pages.Auth;

public class Signup : RobloxPageModel
{
	[BindProperty]
	public string username { get; set; }
	[BindProperty]
	public string password { get; set; }
	[FromForm(Name = "h-captcha-response")]
	public string? hCaptchaResponse { get; set; }
	public string siteKey => Aisaka.Configuration.HCaptchaPublicKey;
	public string? errorMessage { get; set; }
	public bool signupDisabled { get; set; }
	public string? discordUsername { get; set; }

	private const string DiscordCookieName = "discord_verification_token";
	private static string DiscordCacheKey(string token) => $"discord_user_verification:{token}";

	private async Task<(long discordId, string username, string accessToken)?> ResolveDiscordToken()
	{
		var token = HttpContext.Request.Cookies[DiscordCookieName];
		if (string.IsNullOrEmpty(token)) return null;

		var raw = await Aisaka.Services.Cache.distributed.StringGetAsync(DiscordCacheKey(token));
		if (raw == null) return null;

		try
		{
			var doc = JsonDocument.Parse(raw);
			var id = long.Parse(doc.RootElement.GetProperty("id").GetString()!);
			var name = doc.RootElement.GetProperty("username").GetString()!;
			doc.RootElement.TryGetProperty("access_token", out var tokenEl);
			var accessToken = tokenEl.ValueKind == JsonValueKind.String ? tokenEl.GetString()! : string.Empty;
			return (id, name, accessToken);
		}
		catch { return null; }
	}

	private void FeatureCheck()
	{
		try
		{
			FeatureFlags.FeatureCheck(FeatureFlag.SignupEnabled);
		}
		catch (RobloxException)
		{
			errorMessage = "Signup is disabled at this time. Try again later.";
			signupDisabled = true;
		}
	}

	// these prob shouldnt redirect to the discord auth or they should idk whatever it wont hurt
	public async Task<IActionResult> OnGet()
	{
		if (userSession != null)
			return new RedirectResult("/home");

		FeatureCheck();
		if (signupDisabled) return new PageResult();

		var discord = await ResolveDiscordToken();
		if (discord == null)
			return new RedirectResult($"https://apis.{Aisaka.Configuration.ReallyBasedUrl}/v1/discord/url");

		discordUsername = discord.Value.username;
		return new PageResult();
	}

	public async Task<IActionResult> OnPost()
	{
		if (FeatureFlags.IsDisabled(FeatureFlag.SignupEnabled))
		{
			Writer.Info(LogGroup.SignUp, "Sign up rejected due to fflag");
			errorMessage = "Sign ups are currently closed.";
			signupDisabled = true;
			return new PageResult();
		}

		var discord = await ResolveDiscordToken();
		if (discord == null)
			return new RedirectResult($"https://apis.{Aisaka.Configuration.ReallyBasedUrl}/v1/discord/url");
		discordUsername = discord.Value.username;

		var ip = ControllerBase.GetIP(ControllerBase.GetRequesterIpRaw(HttpContext));
		if (!await services.cooldown.TryCooldownCheck("signup:step1:" + ip, TimeSpan.FromSeconds(5)))
		{
			Writer.Info(LogGroup.SignUp, "Sign up failed, cooldown step 1");
			errorMessage = "Too many attempts. Try again in about 5 seconds.";
			return new PageResult();
		}
		if (!await HCaptcha.IsValid(rawIpAddress, hCaptchaResponse))
		{
			errorMessage = "Your captcha could not be verified. Please try again.";
			return new PageResult();
		}

		if (string.IsNullOrEmpty(username))
		{
			errorMessage = "Please enter a username.";
			return new PageResult();
		}

		await using var redLock = await Aisaka.Services.Cache.redLock.CreateLockAsync(
		    "SignUpV1:" + username.ToLowerInvariant(), TimeSpan.FromMinutes(1));
		if (!redLock.IsAcquired)
		{
			errorMessage = "There was a recent attempt to sign up with this username. Try again in a minute.";
			return new PageResult();
		}

		await using var discordLock = await Aisaka.Services.Cache.redLock.CreateLockAsync(
		    "DiscordLinkV1:" + discord.Value.discordId, TimeSpan.FromMinutes(1));
		if (!discordLock.IsAcquired)
		{
			errorMessage = "Please try again later.";
			return new PageResult();
		}

		if (await services.users.IsDiscordUsed(discord.Value.discordId))
		{
			errorMessage = "This Discord account is already linked to another Aisaka account.";
			return new PageResult();
		}

		var usernameValid = await services.users.IsUsernameValid(username);
		if (!usernameValid)
		{
			errorMessage = "Invalid Username. It must start and end with a letter or number, be between 3 and 20 characters, and contain at most one special character (space, period, or underscore).";
			return new PageResult();
		}

		var nameAvailable = await services.users.IsNameAvailableForSignup(username);
		if (!nameAvailable)
		{
			errorMessage = "Username is already taken.";
			return new PageResult();
		}

		var passwordValid = services.users.IsPasswordValid(password);
		if (!passwordValid)
		{
			errorMessage = "Password is too simple.";
			return new PageResult();
		}

		if (!await services.users.ShouldAllowCreation(ip))
		{
			errorMessage = "Registration is not available at this time. Try again in a few hours, or contact a staff member.";
			return new PageResult();
		}

		var signupFinalKey = "signup:step2:" + ip;
		if (!await services.cooldown.TryCooldownCheck(signupFinalKey, TimeSpan.FromMinutes(5)))
		{
			errorMessage = "Too many attempts. Try again in about 5 minutes.";
			return new PageResult();
		}

		Aisaka.Dto.Users.UserId createdUser;
		try
		{
			createdUser = await services.users.CreateUserWithDiscordLink(username, password, Gender.Unknown, discord.Value.discordId);
		}
		catch (DiscordAlreadyLinkedException)
		{
			Writer.Info(LogGroup.SignUp, "Discord link conflict during signup for username {0}", username);
			errorMessage = "This Discord account is already linked to another Aisaka account.";
			return new PageResult();
		}
		catch (Exception)
		{
			await services.cooldown.ResetCooldown(signupFinalKey);
			throw;
		}

		await GuildJoin.TryAddToGuild(discord.Value.accessToken, discord.Value.discordId);

		// Burn the token so it can't be reused.
		var token = HttpContext.Request.Cookies[DiscordCookieName];
		if (token != null)
		{
			await Aisaka.Services.Cache.distributed.StringSetAsync(DiscordCacheKey(token), "", TimeSpan.FromSeconds(1));
			HttpContext.Response.Cookies.Delete(DiscordCookieName);
		}

		var sess = await services.users.CreateSession(createdUser.userId);
		var sessionCookie = Aisaka.WebCore.Middleware.SessionMiddleware.CreateJwt(new Middleware.JwtEntry()
		{
			sessionId = sess,
			createdAt = DateTimeOffset.Now.ToUnixTimeSeconds(),
			userId = createdUser.userId,
		});
		HttpContext.Response.Cookies.Append(Middleware.SessionMiddleware.CookieName, sessionCookie, new CookieOptions()
		{
			Secure = true,
			HttpOnly = true,
			Expires = DateTimeOffset.Now.Add(TimeSpan.FromDays(364)),
			IsEssential = true,
			Path = "/",
			Domain = $".{Aisaka.Configuration.ReallyBasedUrl}",
			SameSite = SameSiteMode.Lax,
		});

		if (FeatureFlags.IsEnabled(FeatureFlag.CreatePlaceSelfService))
		{
			var asset = await services.assets.CreatePlace(createdUser.userId, CreatorType.User, createdUser.userId);
			await services.games.CreateUniverse(asset.placeId);
		}

		return Redirect("/home");
	}
}
