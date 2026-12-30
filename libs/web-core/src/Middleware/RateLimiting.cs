using System.Threading.RateLimiting;
using Aisaka.Models.Sessions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace Aisaka.WebCore.Middleware;

public static class RateLimiting
{
    private const int GlobalPermitLimit = 300;
    private const int UserPermitLimit = 120;
    private const int StrictPermitLimit = 20;

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                IsExempt(ctx)
                    ? RateLimitPartition.GetNoLimiter(RccKey)
                    : RateLimitPartition.GetFixedWindowLimiter("ip:" + ClientIp(ctx),
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = GlobalPermitLimit,
                            Window = Window,
                            QueueLimit = 0,
                        }));
            options.AddPolicy(RateLimitPolicies.User, ctx =>
                IsExempt(ctx)
                    ? RateLimitPartition.GetNoLimiter(RccKey)
                    : RateLimitPartition.GetSlidingWindowLimiter(UserOrIpKey(ctx),
                        _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = UserPermitLimit,
                            Window = Window,
                            SegmentsPerWindow = 6,
                            QueueLimit = 0,
                        }));

            options.AddPolicy(RateLimitPolicies.Strict, ctx =>
                IsExempt(ctx)
                    ? RateLimitPartition.GetNoLimiter(RccKey)
                    : RateLimitPartition.GetSlidingWindowLimiter("ip:" + ClientIp(ctx),
                        _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = StrictPermitLimit,
                            Window = Window,
                            SegmentsPerWindow = 6,
                            QueueLimit = 0,
                        }));

            options.OnRejected = async (context, token) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)retryAfter.TotalSeconds).ToString();

                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.ContentType = "application/json";
                await context.HttpContext.Response.WriteAsJsonAsync(new
                {
                    errors = new[] { new { code = 0, message = "Too many requests. Try again later." } },
                }, token);
            };
        });

        return services;
    }

    private const string RccKey = "rcc-request";
    private static bool IsExempt(HttpContext ctx)
    {
        var accessKey = ctx.Request.Headers["accesskey"].ToString();
        if (Aisaka.Configuration.IsAuthorizedGameOrRccRequest(accessKey))
            return true;

        var userAgent = ctx.Request.Headers.UserAgent.ToString();
        return userAgent.Contains("Roblox/WinInet") || userAgent.Contains("Roblox/Darwin");
    }

    private static string ClientIp(HttpContext ctx)
    {
        try { return RequestIp.GetRaw(ctx); }
        catch { return "unknown"; }
    }

    private static string UserOrIpKey(HttpContext ctx)
    {
        if (SessionMiddleware.GetSession(ctx) is { } session)
            return "user:" + session.userId;
        return "ip:" + ClientIp(ctx);
    }
}
