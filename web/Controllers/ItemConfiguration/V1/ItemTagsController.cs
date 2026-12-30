using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.ItemConfiguration
{
    [ApiController]
    [Route("/v1/item-tags")]
    [Host("itemconfiguration.caelus.lol")]
    public class ItemTagsControllerV1 : ControllerBase
    {
        // todo: figure out what these are... (some sort of searching metadata?)
        [HttpGet]
        public dynamic GetTagsNoOp(string ItemIds)
        {
            // ItemIds is csv of "AssetId:21070012"
            return new
            {
                data = new List<int>(),
            };
        }

        [HttpGet("metadata")]
        public dynamic GetItemTagsMetadata()
        {
            return new
            {
                isItemTagsFeatureEnabled = false,
                enabledAssetTypes = new List<string>()
                {
                    "Hat", "HairAccessory", "FaceAccessory", "NeckAccessory", "ShoulderAccessory", "BackAccessory",
                    "FrotnAccessory", "WaistAccessory",
                },
                maximumItemTagsPerItem = 5,
            };
        }
    }
}