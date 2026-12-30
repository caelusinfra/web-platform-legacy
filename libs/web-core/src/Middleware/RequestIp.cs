using Microsoft.AspNetCore.Http;

namespace Aisaka.WebCore.Middleware;

public static class RequestIp
{
    public static string GetRaw(HttpContext ctx)
    {
        if (ctx.Request.Headers.TryGetValue("CF-Connecting-IP", out var xff) && !string.IsNullOrEmpty(xff))
        {
            var first = xff.ToString().Split(',', StringSplitOptions.TrimEntries)[0];
            if (!string.IsNullOrEmpty(first))
                return first;
        }

        var ipString = ctx.Connection.RemoteIpAddress?.ToString();
        if (string.IsNullOrEmpty(ipString))
            throw new Exception("Bad IP address - empty or null string");
        return ipString;
    }
}