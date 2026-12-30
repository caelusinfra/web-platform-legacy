using System.Text.Json;
using System.Text.Json.Serialization;
using JWT;
using JWT.Algorithms;
using JWT.Exceptions;
using JWT.Serializers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Aisaka.Dto.Users;
using Aisaka.Models.Sessions;
using Aisaka.Models.Users;
using Aisaka.Services;
using Aisaka.Services.OAuth;
using Aisaka.Services.Exceptions;
using ServiceProvider = Aisaka.Services.ServiceProvider;

namespace Aisaka.WebCore.Middleware;

public class JwtEntry
{
    public string sessionId { get; set; }
    public long createdAt { get; set; }
    public long userId { get; set; }
}

public class SessionMiddleware
{
    private RequestDelegate _next;
    public const string CookieName = ".ROBLOSECURITY";
    public const string CookieNameOAuth = ".RBXID";
    // JWT Config
    private static readonly IJwtAlgorithm Algorithm = new HMACSHA512Algorithm();
    private static readonly IJsonSerializer Serializer = new JsonNetSerializer();
    private static readonly IBase64UrlEncoder UrlEncoder = new JwtBase64UrlEncoder();
    private static readonly IDateTimeProvider DateTimeProvider = new UtcDateTimeProvider();
    private static readonly IJwtValidator Validator = new JwtValidator(Serializer, DateTimeProvider);

    private static readonly IJwtEncoder Encoder = new JwtEncoder(Algorithm, Serializer, UrlEncoder);
    private static readonly IJwtDecoder Decoder = new JwtDecoder(Serializer, Validator, UrlEncoder, Algorithm);

    private static string cookieJwtKey { get; set; }

    public static void Configure(string newJwtKey)
    {
        if (cookieJwtKey != null) throw new Exception("Already configured");
        cookieJwtKey = newJwtKey;
    }


    public SessionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public static string CreateJwt<T>(T obj)
    {
        var token = Encoder.Encode(obj, cookieJwtKey);
        if (token == null) throw new NullReferenceException();
        return token;
    }

    public static T DecodeJwt<T>(string token)
    {
        var json = Decoder.Decode(token, cookieJwtKey, verify: true);
        if (json == null) throw new NullReferenceException();
        var result = JsonSerializer.Deserialize<T>(json);
        if (result == null) throw new NullReferenceException();
        return result;
    }

    private async Task OnBadSession(HttpContext ctx)
    {
        ctx.Response.Cookies.Delete(CookieName);
        await _next(ctx);
    }

    public static UserSession? GetSession(HttpContext ctx)
    {
        if (ctx.Items[CookieName] is UserSession cookieSession) return cookieSession;
        if (ctx.Items[CookieNameOAuth] is UserSession oauthSession) return oauthSession;
        return null;
    }

    private static async Task TryResolveSessionFromOAuthToken(HttpContext ctx, string token)
    {
        var payload = OAuth.ValidateAccessToken(token);
        if (payload == null) return;

        try
        {
            using var users = ServiceProvider.GetOrCreate<UsersService>();
            var userInfo = await users.GetUserById(payload.userId);
            if (userInfo.accountStatus is AccountStatus.Forgotten or AccountStatus.MustValidateEmail
                or AccountStatus.Suppressed or AccountStatus.Poisoned or AccountStatus.Deleted)
                return;

            ctx.Items[CookieNameOAuth] = new UserSession(userInfo.userId, userInfo.username, userInfo.displayName,
                userInfo.created, userInfo.accountStatus, 0, "oauth:" + payload.jti);
        }
        catch (RecordNotFoundException)
        {
        }
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        var currentPath = ctx.Request.Path.ToString().ToLower();

        var authHeader = ctx.Request.Headers.Authorization.ToString();
        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var bearerToken = authHeader["Bearer ".Length..].Trim();
            if (!string.IsNullOrWhiteSpace(bearerToken))
            {
                await TryResolveSessionFromOAuthToken(ctx, bearerToken);
            }
        }

        try
        {
            if (ctx.Request.Cookies.ContainsKey(CookieName))
            {
                var cookie = ctx.Request.Cookies[CookieName];
                if (string.IsNullOrWhiteSpace(cookie))
                {
                    await OnBadSession(ctx);
                    return;
                }

                var decodedResult = DecodeJwt<JwtEntry>(cookie);
                if (!string.IsNullOrEmpty(decodedResult.sessionId))
                {
                    using var users = ServiceProvider.GetOrCreate<UsersService>();
                    using var accountInformation = ServiceProvider.GetOrCreate<AccountInformationService>();

                    UserInfo userInfo;
                    try
                    {
                        var sessResult = await users.GetSessionById(decodedResult.sessionId);

                        // SECURITY FIX: Validate that the JWT's userId matches the session's userId
                        if (decodedResult.userId != sessResult.userId)
                        {
                            await OnBadSession(ctx);
                            return;
                        }

                        userInfo = await users.GetUserById(sessResult.userId);
                    }
                    catch (RecordNotFoundException)
                    {
                        await OnBadSession(ctx);
                        return;
                    }
                    if (userInfo.accountStatus is AccountStatus.Forgotten or AccountStatus.MustValidateEmail)
                    {
                        await OnBadSession(ctx);
                        return; // Don't add session - pretend user doesn't exist
                    }

                    ctx.Items[CookieName] = new UserSession(userInfo.userId, userInfo.username, userInfo.displayName, userInfo.created, userInfo.accountStatus, 0, decodedResult.sessionId);
                    if (userInfo.accountStatus is AccountStatus.Suppressed or AccountStatus.Poisoned
                        or AccountStatus.Deleted)
                    {
                        // allow access to other auth pages, as well as "discord" url
                        if (!currentPath.StartsWith("/auth/"))
                        {
                            ctx.Response.StatusCode = 302;
                            ctx.Response.Headers.Append("location", "/auth/notapproved");
                            return;
                        }
                    }
                    if (!currentPath.StartsWith("/thumbs/") && !currentPath.StartsWith("/images/")
                        && users.TrySetOnlineTimeUpdated(userInfo.userId))
                    {
                        var bgUserId = userInfo.userId;
                        _ = Task.Run(async () =>
                        {
                            try
                            {
                                using var bg = ServiceProvider.GetOrCreate<UsersService>();
                                await bg.UpdateOnlineStatus(bgUserId);
                                await bg.GrantDailyStipendIfDue(bgUserId);
                            }
                            catch (System.Exception ex)
                            {
                                Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.UsersService,
                                    "background presence/stipend failed for {0}: {1}", bgUserId, ex.Message);
                            }
                        });
                    }

                    if (currentPath == "/")
                    {
                        // Redirect to homepage
                        ctx.Response.StatusCode = 302;
                        ctx.Response.Headers.Append("location", "/home");
                        return;
                    }
                }
            }
        }
        catch (System.Exception e) when (e is InvalidTokenPartsException or NullReferenceException or FormatException)
        {
            ctx.Response.Cookies.Delete(CookieName);
        }
        await _next(ctx);
    }
}

public static class SessionMiddlewareExtensions
{
    public static IApplicationBuilder UseRobloxSessionMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SessionMiddleware>();
    }
}
