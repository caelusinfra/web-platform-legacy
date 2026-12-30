using System.IO.Compression;
using Aisaka.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Aisaka.WebCore.Middleware
{
    public class RequestDecompressionMiddleware
    {
        private readonly RequestDelegate _next;

        public RequestDecompressionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext ctx)
        {
            try
            {
                if (ctx.Request.Headers.TryGetValue("Content-Encoding", out var enc))
                {
                    var encStr = enc.ToString().ToLowerInvariant();

                    if (encStr.Contains("gzip"))
                    {
                        ctx.Request.Headers.Remove("Content-Encoding");
                        ctx.Request.Body = new GZipStream(ctx.Request.Body, CompressionMode.Decompress, leaveOpen: false);
                    }
                    else if (encStr.Contains("deflate"))
                    {
                        ctx.Request.Headers.Remove("Content-Encoding");
                        ctx.Request.Body = new DeflateStream(ctx.Request.Body, CompressionMode.Decompress, leaveOpen: false);
                    }
                }
            }
            catch (Exception e)
            {
                Writer.Info(LogGroup.HttpRequest, "Failed to set up request decompression: {0}", e.Message);
            }

            await _next(ctx);
        }
    }

    public static class RequestDecompressionMiddlewareExtensions
    {
        public static IApplicationBuilder UseRobloxRequestDecompression(this IApplicationBuilder app)
        {
            return app.UseMiddleware<RequestDecompressionMiddleware>();
        }
    }
}