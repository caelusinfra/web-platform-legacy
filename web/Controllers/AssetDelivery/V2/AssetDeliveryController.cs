using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Aisaka.Services.Exceptions;

namespace Aisaka.Web.Controllers.AssetDelivery
{
    [ApiController]
    [Route("/v2")]
    [Host("assetdelivery.caelus.lol")]
    public class AssetDeliveryControllerV2 : ControllerBase
    {
        [HttpGet("asset"), HttpPost("asset"), DisableRateLimiting]
        public async Task<ActionResult<dynamic>> GetAssetByIdV2([FromQuery] long id)
        {
            try
            {
                var details = await services.assets.GetAssetCatalogInfo(id);
                var assetTypeId = (int)details.assetType;

                return Ok(new
                {
                    locations = new
                    {
                        assetFormat = "source",
                        location = $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset/?id={id}"
                    },
                    requestId = Guid.NewGuid().ToString(),
                    IsHashDynamic = false,
                    IsCopyrightProtected = false,
                    isArchived = false,
                    assetTypeId = assetTypeId,
                });
            }
            catch (RecordNotFoundException)
            {
                return NotFound();
            }
        }
    }
}