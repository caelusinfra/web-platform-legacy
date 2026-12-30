using Aisaka.ConfigurationV2;
using Aisaka.WebCore.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Api
{
    [ApiController]
    [Route("/")]
    [Host("api.caelus.lol")]
    public class ApiControllerV1 : ControllerBase
    {
        private readonly IWebSettingsProvider _webSettingsProvider;
        
        public ApiControllerV1(IWebSettingsProvider webSettingsProvider)
        {
            _webSettingsProvider = webSettingsProvider;
        }

        // TODO(paranoia) 8/17/2026
        // This should be moved to https://apis.caelus.lol/version-compatibility/md5-hashes
        // or https://versioncompatiblity.caelus.lol/GetAllowedMD5Hashes
        [RequireRccRequest]
        [HttpGet("GetAllowedMD5Hashes")]
        public async Task<ActionResult<dynamic>> GetAllowedMD5Hashes()
        {
            string allowedMd5Hashes = await _webSettingsProvider.GetSettingAsync("VersionCompatiblity", "AllowedMD5Hashes") ?? "";
            List<string> hashList = allowedMd5Hashes
                .Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(h => h.Trim())
                .ToList();

            return new
            {
                data = hashList
            };
        }

        [HttpGet("sponsoredpage/list-json")]
        [HttpGet("mobile-ads/v1/get-ad-details")]
        [HttpGet("incoming-items/counts")]
        public dynamic IncomingItems()
        {
            // may not be necessary
            return new
            {
                success = true
            };
        }

        [HttpGet("userblock/getblockedusers")]
        public dynamic GetBlockedUsers()
        {
            // TODO: implement user blocking
            return new {};
        }

        [HttpPost("device/initialize")]
        public IActionResult DeviceInitialize()
        {
            return Ok(new {
                browserTrackerId = (string)null,
                appDeviceIdentifier = (string)null
            });
        }
    }
}
