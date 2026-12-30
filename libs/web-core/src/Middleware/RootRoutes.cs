using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Aisaka.WebCore.Middleware;

public class RootRoutesMiddleware
{
    private readonly RequestDelegate _next;

    public RootRoutesMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    private static readonly string robotsTxt = BuildRobotsTxt();
    private static string BuildRobotsTxt()
    {
        var disallow = new List<string>()
        {
            "/My/*",
            "/Games/*",
            "/Users/*",
            "/Catalog",
            "/Catalog/*",
            "/Internal/*",
        };
        disallow.AddRange(disallow.Select(i => i.ToLower()).ToList());
        return "user-agent: *\n\n" + string.Join("\n", disallow.Select(c => "disallow: " + c)) + "\n\n#" + DateTime.UtcNow.ToString("O");
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        var normalizedPath = ctx.Request.Path.Value?.ToLower() ?? "";
        if (normalizedPath.EndsWith("/"))
        {
            normalizedPath = normalizedPath.Substring(0, normalizedPath.Length - 1);
        }

        if (normalizedPath == "/robots.txt")
        {
            ctx.Response.Headers.ContentType = "text/plain";
            ctx.Response.Headers.CacheControl = new CacheControlHeaderValue()
            {
                Public = true,
                MaxAge = TimeSpan.FromHours(24),
            }.ToString();
            await ctx.Response.WriteAsync(robotsTxt);
            return;
        }

        if (normalizedPath == "" && !ctx.Items.ContainsKey(".ROBLOSECURITY"))
        {
            ctx.Response.StatusCode = 302;
            ctx.Response.Headers.Location = "/auth/home";
            await ctx.Response.WriteAsync("Object moved to <a href=\"/auth/home\">here</a>.");
            return;
        }

        await _next(ctx);
    }
}

public static class RootRoutesMiddlewareExtensions
{
    public static IApplicationBuilder UseRootRoutesMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<RootRoutesMiddleware>();
    }
}
