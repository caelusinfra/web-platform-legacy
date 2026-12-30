using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.ItemConfiguration
{
    [ApiController]
    [Route("/v1")]
    [Host("itemconfiguration.caelus.lol")]
    public class ItemConfigurationControllerV1 : ControllerBase
    {
        [HttpGet("metadata")]
        public dynamic GetMetadata()
        {
            return new
            {
                allowedAssetTypeForUpload = (object?)null,
                allowedAssetTypesForRelease = (object?)null,
                allowedAssetTypesForFree = new List<string>() { "Plugin" },
                allowedAssetTypesForSaleAvailabilityLocations = new List<string>()
                {
                    "Hat",
                    "HairAccessory",
                    "FaceAccessory",
                    "NeckAccessory",
                    "ShoulderAccessory",
                    "FrontAccessory",
                    "BackAccessory",
                    "WaistAccessory",
                },
            };
        }
    }
}