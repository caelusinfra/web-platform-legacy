using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services;
using Aisaka.Web.WebsiteModels.Catalog;

namespace Aisaka.Web.Controllers.Develop
{
    [ApiController]
    [Route("/v1/assets")]
    [Host("develop.caelus.lol")]
    public class AssetsControllerV1 : ControllerBase
    {
        [HttpGet]
        public async Task<dynamic> MultiGetAssetInfo(string assetIds)
        {
            var splitIds = assetIds.Split(",").Select(long.Parse).ToList();
            if (splitIds.Count > 100) throw new BadRequestException();
            var details = await services.assets.MultiGetAssetDeveloperDetails(splitIds);
            return new
            {
                data = details,
            };
        }

        [HttpPatch("{assetId:long}")]
        public async Task UpdateAsset(long assetId, [Required, FromBody] UpdateAssetRequest request)
        {
            await services.assets.ValidatePermissions(assetId, safeUserSession.userId);

            await services.assets.UpdateAsset(assetId, request.description, request.name, request.genres.First(),
                request.isCopyingAllowed, request.enableComments);
        }

        [HttpPost("{assetId:long}/icon")]
        public async Task<dynamic> UploadAssetIcon(long assetId, [FromForm(Name = "icon")] IFormFile icon)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.UploadContentEnabled);

            // ensure the caller has permission to modify the asset
            await services.assets.ValidatePermissions(assetId, safeUserSession.userId);

            // create manual icon from stream (will validate / store / set moderation status)
            await services.assets.CreateManualGameIcon(assetId, icon.OpenReadStream());

            return new { success = true };
        }

        [HttpGet("genres")]
        public RobloxCollection<Models.Assets.Genre> GetAssetGenres()
        {
            return new RobloxCollection<Models.Assets.Genre>()
            {
                data = Enum.GetValues<Models.Assets.Genre>(),
            };
        }
    }
}