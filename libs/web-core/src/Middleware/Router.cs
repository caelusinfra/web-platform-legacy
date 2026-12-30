using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Aisaka.WebCore.Middleware
{
    public class ApiRouterMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IServiceProvider _services;
        private volatile bool _initialized;
        private readonly object _initLock = new();
        private HashSet<string> _subdomainWhitelist = new(StringComparer.OrdinalIgnoreCase);

        public ApiRouterMiddleware(RequestDelegate next, IServiceProvider services)
        {
            _next = next ?? throw new ArgumentNullException(nameof(next));
            _services = services ?? throw new ArgumentNullException(nameof(services));
        }
        private void EnsureInitialized()
        {
            if (_initialized) return;
            lock (_initLock)
            {
                if (_initialized) return;

                var sources = (_services.GetService(typeof(IEnumerable<EndpointDataSource>))
                               as IEnumerable<EndpointDataSource>)
                              ?? Enumerable.Empty<EndpointDataSource>();

                var whitelist = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var endpoint in sources.SelectMany(s => s.Endpoints))
                {
                    var hostMeta = endpoint.Metadata.GetMetadata<IHostMetadata>();
                    if (hostMeta != null)
                    {
                        foreach (var host in hostMeta.Hosts)
                        {
                            var dot = host.IndexOf('.');
                            if (dot > 0 && host.EndsWith($".{Aisaka.Configuration.ReallyBasedUrl}", StringComparison.OrdinalIgnoreCase))
                                whitelist.Add(host[..dot]);
                        }
                    }
                }

                _subdomainWhitelist = whitelist;
                _initialized = true;
            }
        }

        public async Task InvokeAsync(HttpContext context)
        {
            EnsureInitialized();

            // Normalize path, specifically due to mobile clients trying to send requests with multiple slashes.
            var rawPath = context.Request.Path.HasValue ? context.Request.Path.Value! : "/";
            var path = NormalizePath(rawPath);
            context.Request.Path = new PathString(path);

            var host = (context.Request.Host.Host ?? "").ToLowerInvariant();

            // For compatibility with ECS frontend until we replace it
            if (path.StartsWith("/apisite/", StringComparison.OrdinalIgnoreCase))
            {
                var segs = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (segs.Length >= 2 && _subdomainWhitelist.Contains(segs[1]))
                {
                    var sub = segs[1].ToLowerInvariant();
                    context.Request.Path = segs.Length > 2
                        ? new PathString("/" + string.Join("/", segs.Skip(2)))
                        : new PathString("/");
                    RewriteHost(context, sub + $".{Aisaka.Configuration.ReallyBasedUrl}");
                    await _next(context);
                    return;
                }

                context.Response.StatusCode = 404;
                await context.Response.WriteAsync("Not found");
                return;
            }

            if (host == $"www.{Aisaka.Configuration.ReallyBasedUrl}")
            {
                if (IsThumbnailPath(path))
                    RewriteHost(context, $"thumbnails.{Aisaka.Configuration.ReallyBasedUrl}");

                await _next(context);
                return;
            }

            if (host.EndsWith($".{Aisaka.Configuration.ReallyBasedUrl}", StringComparison.OrdinalIgnoreCase))
            {
                await _next(context);
                return;
            }

            context.Response.StatusCode = 404;
            await context.Response.WriteAsync("Not found");
        }

        private static void RewriteHost(HttpContext context, string newHost)
        {
            var port = context.Request.Host.Port;
            context.Request.Host = port.HasValue
                ? new HostString(newHost, port.Value)
                : new HostString(newHost);
            context.Request.Headers["Host"] = port.HasValue ? $"{newHost}:{port.Value}" : newHost;
        }
        private static bool IsThumbnailPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            return path.StartsWith("/v1/users/avatar", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/v1/users/outfits", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/v1/groups/icons", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/v1/games/icons", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/v1/games/multiget/thumbnail", StringComparison.OrdinalIgnoreCase)
                || string.Equals(path, "/v1/assets", StringComparison.OrdinalIgnoreCase)
                || string.Equals(path, "/v1/batch", StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return "/";
            if (path[0] == '/' && path.IndexOf("//", StringComparison.Ordinal) < 0)
                return path;
            var sb = new System.Text.StringBuilder(path.Length);
            var lastSlash = false;
            foreach (var ch in path)
            {
                if (ch == '/')
                {
                    if (lastSlash) continue;
                    lastSlash = true;
                }
                else
                {
                    lastSlash = false;
                }
                sb.Append(ch);
            }
            var result = sb.ToString();
            return result.StartsWith('/') ? result : "/" + result;
        }
    }

    public static class ApiRouterMiddlewareExtensions
    {
        public static IApplicationBuilder UseApiRouting(this IApplicationBuilder app)
            => app.UseMiddleware<ApiRouterMiddleware>();
    }
}
