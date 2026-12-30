using Microsoft.AspNetCore.Mvc;


using Aisaka.Dto.ClientSettings.Responses;
using Microsoft.AspNetCore.Routing;
using System.ComponentModel.DataAnnotations;

namespace Aisaka.ClientSettings.Controllers
{
    [ApiController]
    [Route("/v1/settings")]
    [Host("clientsettingscdn.caelus.lol")]
    public class ClientSettingsCdnControllerV1 : ControllerBase
    {
        private readonly IClientSettingsService _clientSettingsService;
        
        public ClientSettingsCdnControllerV1(IClientSettingsService clientSettingsService)
        {
            _clientSettingsService = clientSettingsService;
        }

        [HttpGet("application")]
        public async Task<ActionResult<ClientApplicationSettingsResponse>> GetApplicationSettings([Required, FromQuery] string applicationName)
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