using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Net.Http.Headers;

namespace Aisaka.WebCore.Middleware;

public class FrontendProxyMiddleware
{
    private RequestDelegate _next;

    public FrontendProxyMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    private static HttpClient _httpClient { get; set; } = new(new HttpClientHandler()
    {
        AllowAutoRedirect = false,
    });

    private async Task<HttpResponseMessage> ProxyRequestAsync(HttpContext ctx, string url)
    {
        long port = 3000;
        var fullUrl = $"http://web:{port}" + url;
        var safeUrl = new Uri(fullUrl);
        var result = await _httpClient.GetAsync(safeUrl);
        return result;
    }

    public void HandleProxyResult(string url, string? contentType, int statusCode, string? locationHeader, HttpContext ctx)
    {
        ctx.Response.ContentType = contentType ?? "text/html";
        ctx.Response.StatusCode = statusCode;
        // required for redirects
        if (locationHeader != null)
        {
            ctx.Response.Headers["location"] = locationHeader;
        }
        // cache _next stuff
#if RELEASE
        if (url.StartsWith("/_next/") && statusCode == 200)
        {
            ctx.Response.Headers.CacheControl = new CacheControlHeaderValue()
            {
                MaxAge = TimeSpan.FromDays(30),
                Public = true,
            }.ToString();
        }
#endif
        // tell cloudflare to STOP CACHING 404 ERRORS ON NEW NEXTJS FILES!!!!!
        if (statusCode == 404 || (statusCode > 499 && statusCode < 599))
        {
            ctx.Response.Headers.CacheControl = new CacheControlHeaderValue()
            {
                MaxAge = TimeSpan.Zero,
                Public = true,
                NoCache = true,
                MustRevalidate = true,
            }.ToString();
        }
    }

    public async Task InvokeAsync(HttpContext ctx)
    {

        var requestUrl = ctx.Request.GetEncodedPathAndQuery();

        var requestHost = ctx.Request.Host.Host?.ToLowerInvariant() ?? string.Empty;
        if (!requestHost.Equals($"www.{Aisaka.Configuration.ReallyBasedUrl}", StringComparison.OrdinalIgnoreCase))
        {
            await _next(ctx);
            return;
        }

        if (ctx.GetEndpoint() != null)
        {
            await _next(ctx);
            return;
        }

        // unauthenticated users get bounced to the auth flow
        if (SessionMiddleware.GetSession(ctx) == null)
        {
            ctx.Response.StatusCode = 302;
            ctx.Response.Headers.Location = "/auth/home";
            await ctx.Response.WriteAsync("Object moved to <a href=\"/auth/home\">here</a>.");
            return;
        }

        // do not cache stuff at all rn (:
        using var result = await ProxyRequestAsync(ctx, requestUrl);
    
        string? contentType = result.Content.Headers.ContentType?.ToString();
        string? locationHeader = result.Headers.Location?.ToString();
        int statusCode = (int)result.StatusCode;
    
        HandleProxyResult(requestUrl, contentType, statusCode, locationHeader, ctx);
    
        using var resultStream = await result.Content.ReadAsStreamAsync();
        await resultStream.CopyToAsync(ctx.Response.Body);
    }

}
