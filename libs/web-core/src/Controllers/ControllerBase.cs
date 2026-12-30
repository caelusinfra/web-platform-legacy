using System.Security.Cryptography;
using System.Text;
using Aisaka.Models.Sessions;
using Aisaka.Services.Exceptions;
using Microsoft.AspNetCore.Http;

namespace Aisaka.WebCore.Controllers
{
    public class ControllerBase : Microsoft.AspNetCore.Mvc.Controller
    {
        protected ControllerServices services { get; set; }

#if DEBUG
        public UserSession? userSessionForTests { get; set; }
#endif

        protected Aisaka.Models.Sessions.UserSession? userSession
        {
            get
            {
#if DEBUG
                if (userSessionForTests != null)
                    return userSessionForTests;
#endif
                return Aisaka.WebCore.Middleware.SessionMiddleware.GetSession(HttpContext);
            }
        }

        /// <summary>
        /// Equivalent to userSession but it will throw "Unauthorized" if user is not logged in.
        /// </summary>
        /// <exception cref="RobloxException"></exception>
        protected Aisaka.Models.Sessions.UserSession safeUserSession
        {
            get
            {
                if (userSession == null)
                    throw new RobloxException(401, 0, "Unauthorized");
                return userSession;
            }
        }

        public ControllerBase()
        {
            services = new ControllerServices();
        }

        public static string GetRequesterIpRaw(HttpContext ctx)
        {
            return Aisaka.WebCore.Middleware.RequestIp.GetRaw(ctx);
        }

        protected async Task<string> GetRequestBody()
        {
            // if (isGzip)
            // {
            //     using var decompressionStream = new System.IO.Compression.GZipStream(Request.Body, System.IO.Compression.CompressionMode.Decompress);
            //     using var reader = new StreamReader(decompressionStream);
            //     return await reader.ReadToEndAsync();
            // }
            // else
            // {
            //     using var reader = new StreamReader(Request.Body);
            //     return await reader.ReadToEndAsync();
            // }
            using var reader = new StreamReader(Request.Body);
            return await reader.ReadToEndAsync();
        }

        protected static string? GetAccessKeyHeader(HttpRequest request)
        {
            return request.Headers.TryGetValue("accesskey", out var v) && v.Count > 0
                ? v[0]
                : null;
        }

        protected bool isServer
        {
            get => Configuration.IsAuthorizedGameOrRccRequest(GetAccessKeyHeader(Request));
        }

        private string GetRequesterIpRaw()
        {
            return GetRequesterIpRaw(HttpContext);
        }

        /// <summary>
        /// Returns a stable HMAC-SHA256 hash of the given IP address, keyed by the
        /// config-stored <c>IpHashPepper</c>. Optional <paramref name="salt"/> is appended
        /// to the input so callers can produce purpose-scoped hashes from the same IP.
        /// </summary>
        public static string GetIP(string trueIp, string? salt = null)
        {
            var pepper = Aisaka.Configuration.IpHashPepper;
            var input = salt != null ? trueIp + ":" + salt : trueIp;
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(pepper));
            return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(input)));
        }

        /// <summary>
        /// Get the request's IP hash
        /// </summary>
        /// <returns></returns>
        protected string GetIP(string? salt = null)
        {
            return GetIP(GetRequesterIpRaw(), salt);
        }

        /// <summary>
        /// Returns true if the user may perform a Discord-gated action (joining a game, purchasing an
        /// item). When the EnforceDiscordLink flag is on, users without a linked Discord are blocked.
        /// </summary>
        protected async Task<bool> PassesDiscordLinkGate(long userId)
        {
            if (!Aisaka.Services.App.FeatureFlags.FeatureFlags.IsEnabled(
                    Aisaka.Services.App.FeatureFlags.FeatureFlag.EnforceDiscordLink))
                return true;
            return await services.users.IsUserDiscordLinked(userId);
        }

        protected async Task<MemoryStream> GetRequestBodyAsMemoryStream()
        {
            var ms = new MemoryStream();
            // if (isGzip)
            // {
            //     using var decompressionStream = new System.IO.Compression.GZipStream(Request.Body, System.IO.Compression.CompressionMode.Decompress);
            //     await decompressionStream.CopyToAsync(ms);
            // }
            // else
            // {
            //     await Request.Body.CopyToAsync(ms);
            // }
            await Request.Body.CopyToAsync(ms);
            ms.Position = 0;
            return ms;
        }

        protected bool isRCC
        {
            get => Configuration.IsAuthorizedGameOrRccRequest(GetAccessKeyHeader(Request));
        }
    }
}
