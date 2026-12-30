using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Aisaka.WebCore.Middleware;

public class RobloxPlayerCorsMiddleware
{
    private RequestDelegate _next;

    private static bool IsAllowedOrigin(string origin)
    {
        if (origin.Equals($"https://www.{Configuration.ReallyBasedUrl}", StringComparison.OrdinalIgnoreCase))
            return true;
        if (origin.StartsWith("http://localhost", StringComparison.OrdinalIgnoreCase)
            || origin.StartsWith("https://localhost", StringComparison.OrdinalIgnoreCase))
            return true;
        foreach (var csOrigin in Configuration.CSOrigin)
        {
            if (origin.Equals(csOrigin, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public RobloxPlayerCorsMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    private string GenerateCspHeader(bool isAuthenticated)
    {
        var connectSrc = @$"
            'self'
            https://*.{Aisaka.Configuration.ReallyBasedUrl}
            https://*.rbxcdn.com
            https://*.roblox.com
            http://*.rbxcdn.com
            http://*.roblox.com
            wss://*.{Aisaka.Configuration.ReallyBasedUrl}
            wss://*.rbxcdn.com
            wss://*.roblox.com
            ws://*.rbxcdn.com
            ws://*.roblox.com
            https://hcaptcha.com
            https://*.hcaptcha.com
            https://*.cdn.com
        ".Replace("\r", "").Replace("\n", " ");

        // Images
        var imgSrc = "'self' data: https://*.rbxcdn.com https://*.roblox.com http://*.rbxcdn.com http://*.roblox.com";
        if (isAuthenticated)
        {
            imgSrc += " https://*.cdn.com";
        }

        var scriptSrc = @$"
            'unsafe-eval'
            'self'
            https://*.rbxcdn.com
            https://*.roblox.com
            https://hcaptcha.com
            https://*.hcaptcha.com
            https://cdn.jsdelivr.net/npm/bootstrap@5.1.3/dist/js/bootstrap.bundle.min.js
            https://cdn.jsdelivr.net/npm/tailwindcss@4.2.2/dist/lib.min.js
            https://{Aisaka.Configuration.ReallyBasedUrl}
        ".Replace("\r", "").Replace("\n", " ");

        return "default-src 'self'; " +
            "img-src " + imgSrc + "; " +
            "child-src 'self'; " +
            "script-src " + scriptSrc + "; " +
            "frame-src 'self' https://hcaptcha.com https://*.hcaptcha.com https://*.roblox.com https://*.rbxcdn.com; " +
            "style-src 'unsafe-inline' 'self' https://fonts.googleapis.com https://hcaptcha.com https://*.hcaptcha.com https://cdn.jsdelivr.net/npm/bootstrap@5.1.3/dist/css/bootstrap.min.css https://cdn.jsdelivr.net/npm/tailwindcss@4.2.2/index.min.css https://*.roblox.com https://*.rbxcdn.com; " +
            "font-src 'self' fonts.gstatic.com https://*.rbxcdn.com https://*.roblox.com; " +
            "connect-src " + connectSrc + "; " +
            "worker-src 'self';";
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        var origin = ctx.Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin) && IsAllowedOrigin(origin))
        {
            ctx.Response.Headers["Access-Control-Allow-Origin"] = origin;
            ctx.Response.Headers["Vary"] = "Origin";
        }
        ctx.Response.Headers["Access-Control-Allow-Methods"] = "GET, POST, PUT, DELETE, OPTIONS";
        ctx.Response.Headers["Access-Control-Allow-Headers"] = "Content-Type, Authorization, X-CSRF-Token";
        ctx.Response.Headers["Access-Control-Allow-Credentials"] = "true";

        if (ctx.Request.Method == "OPTIONS")
        {
            ctx.Response.StatusCode = 204;
            return;
        }


        var isAuthenticated = ctx.Items.ContainsKey(".ROBLOSECURITY");
        ctx.Response.Headers["Cross-Origin-Opener-Policy"] = "same-origin";
        ctx.Response.Headers["Cross-Origin-Resource-Policy"] = "cross-origin";
        ctx.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
        ctx.Response.Headers["X-XSS-Protection"] = "1; mode=block";
        ctx.Response.Headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains; preload";
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        ctx.Response.Headers["Content-Security-Policy-Report-Only"] = GenerateCspHeader(isAuthenticated);
        await _next(ctx);
    }
}

public static class RobloxPlayerCorsMiddlewareExtensions
{
    public static IApplicationBuilder UseRobloxPlayerCorsMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<RobloxPlayerCorsMiddleware>();
    }
}
