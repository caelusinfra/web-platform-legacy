using System.Text.Json;
using JWT;
using JWT.Algorithms;
using JWT.Exceptions;
using JWT.Serializers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;

namespace Aisaka.WebCore.Middleware;

public class CsrfJwtEntry
{
    public string csrf { get; set; }
    public DateTime createdAt { get; set; }
}

public class CsrfMiddleware
{
    private RequestDelegate _next;

    public const string CookieName = "rbxcsrf4";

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


    public CsrfMiddleware(RequestDelegate next)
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

    public async Task<CsrfJwtEntry?> TryGetCookie(HttpContext ctx)
    {
        if (ctx.Request.Cookies.ContainsKey(CookieName))
        {
            var cookie = ctx.Request.Cookies[CookieName];
            var decodedResult = DecodeJwt<CsrfJwtEntry>(cookie);
            if (!string.IsNullOrEmpty(decodedResult.csrf) &&
                decodedResult.createdAt.Add(TimeSpan.FromMinutes(5)) >= DateTime.UtcNow)
            {
                return decodedResult;
            }
        }

        return null;
    }

    public async Task OnTokenFail(HttpContext ctx)
    {
        var csrfBits = System.Security.Cryptography.RandomNumberGenerator.GetBytes(8);
        var newToken = new CsrfJwtEntry()
        {
            csrf = Convert.ToBase64String(csrfBits),
            createdAt = DateTime.UtcNow,
        };
        var tokenSerialized = CreateJwt(newToken);
        ctx.Response.Cookies.Append(CookieName, tokenSerialized, new()
        {
            SameSite = SameSiteMode.Lax,
            Path = "/",
            IsEssential = true,
            HttpOnly = true,
            MaxAge = TimeSpan.FromMinutes(4),
        });
        await SendTokenFailMessage(ctx, newToken.csrf);
    }

    public async Task SendTokenFailMessage(HttpContext ctx, string csrf)
    {
        ctx.Response.StatusCode = 403;
        ctx.Response.Headers.Append("x-csrf-token", csrf);
        await ctx.Response.WriteAsJsonAsync(new
        {
            errors = new List<dynamic>()
            {
                new
                {
                    code = 0,
                    message = "Token Validation Failed",
                }
            }
        });
    }

    public static List<string> bypassUrls = new()
    {
        // uses built-in RequestVerificationToken, why not use it too??????
        "/auth",
        "/auth/signup",
        "/auth/discord",
        "/internal/report-abuse",
        "/auth/account-deletion",
        "/auth/login",
        "/auth/password-reset",
        "/auth/captcha",
        "/internal/create-place",
        "/internal/promocodes",
        "/auth/notapproved",
        // hubs
        "/chat",
        "/chat/negotiate",
        "/v1/oauth/token",
        "/v1/oauth/revoke",
    };

    private static readonly string[] ExemptUAs =
    {
        "Roblox/WinINet",
        "RobloxStudio/WinINet",
        "Roblox/Darwin",
        "RobloxApp/",
    };

    private static bool IsUaExempt(HttpContext ctx)
    {
        var ua = ctx.Request.Headers.UserAgent.ToString();
        if (string.IsNullOrEmpty(ua))
            return false;
        foreach (var fragment in ExemptUAs)
        {
            if (ua.Contains(fragment, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
#if DEBUG
        var swag = ctx.Request.Headers.Referer;
        if (swag.ToString().EndsWith("/swagger/index.html"))
        {
            await _next(ctx);
            return;
        }
#endif
        var pathLower = ctx.Request.Path.ToString().ToLower();
        if (pathLower.EndsWith("/"))
        {
            pathLower = pathLower.Substring(0, pathLower.Length - 1);
        }
        try
        {
            if (ctx.Request.Method != "GET" && ctx.Request.Method != "OPTIONS" && ctx.Request.Method != "HEAD" && !bypassUrls.Contains(pathLower) && !IsUaExempt(ctx))
            {
                var token = await TryGetCookie(ctx);
                var provided = ctx.Request.Headers["x-csrf-token"].ToList();
                if (token == null)
                {
                    Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.Csrf, "[info] CSRF fail for {0} (P={1})", ctx.Request.GetEncodedUrl(), ctx.Request.Path.ToString());
                    await OnTokenFail(ctx);
                    return;
                }
                else if (provided.Count < 1 ||
                         !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                             System.Text.Encoding.UTF8.GetBytes(provided[0]),
                             System.Text.Encoding.UTF8.GetBytes(token.csrf)))
                {
                    Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.Csrf, "[info] CSRF fail for {0} (P={1})", ctx.Request.GetEncodedUrl(), ctx.Request.Path.ToString());
                    await SendTokenFailMessage(ctx, token.csrf);
                    return;
                }
            }
        }
        catch (System.Exception e) when (e is InvalidTokenPartsException or NullReferenceException or SignatureVerificationException)
        {
            await OnTokenFail(ctx);
            return;
        }

        await _next(ctx);
    }
}

public static class CsrfMiddlewareExtension
{
    public static IApplicationBuilder UseRobloxCsrfMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<CsrfMiddleware>();
    }
}
