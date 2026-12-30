using Microsoft.AspNetCore.Mvc;


using Aisaka.Dto.ClientSettings.Responses;
using Microsoft.AspNetCore.Routing;
using System.ComponentModel.DataAnnotations;

namespace Aisaka.ClientSettings.Controllers
{
    [ApiController]
    [Route("/v2/settings")]
    [Host("clientsettingscdn.caelus.lol")]
    public class ClientSettingsCdnControllerV2 : ControllerBase
    {
        private readonly IClientSettingsService _clientSettingsService;
        
        public ClientSettingsCdnControllerV2(IClientSettingsService clientSettingsService)
        {
            _clientSettingsService = clientSettingsService;
        }

        [HttpGet("application/{applicationName}")]
        public async Task<ActionResult<ClientApplicationSettingsResponse>> GetApplicationSettings([Required] string applicationName)
        {
            var settings = await _clientSettingsService.GetSettingsForApplication(applicationName);

            if (settings == null)
                return NotFound(new ClientApplicationSettingsResponse
                    {
                        ApplicationSettings = new Dictionary<string, object>()
                    });

            return Ok(new ClientApplicationSettingsResponse
            {
                ApplicationSettings = settings
            });
        }
    }
}