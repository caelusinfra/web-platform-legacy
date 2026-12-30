using Microsoft.AspNetCore.Mvc;
using Type = Aisaka.Models.Assets.Type;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services.Exceptions;

namespace Aisaka.Web.Controllers.Data
{
    [ApiController]
    [Route("/")]
    [Host("data.caelus.lol")]
    public class DataController : ControllerBase
    {
        private static int pendingAssetUploads { get; set; } = 0;
        private static readonly Mutex pendingAssetUploadsMux = new();

        [HttpPost("ide/publish/UploadFromCloudEdit")]
        [HttpPost("Data/Upload.ashx")]
        public async Task<dynamic> UploadPlaceFromStudio(long? assetId = null)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.UploadContentEnabled);
            long placeId = assetId ?? 0;
            long userId = 0;
            if (placeId == 0)
            {
                long.TryParse(Request.Headers["roblox-place-id"].ToString(), out placeId);
            }

            var info = await services.assets.GetAssetCatalogInfo(placeId);
            bool canUpload = false;
            if (userSession != null)
            {
                userId = userSession.userId;
                canUpload = await services.assets.CanUserModifyItem(placeId, userSession.userId);
            }

            if (!canUpload)
            {
                userId = info.creatorTargetId;
                canUpload = isRCC;
            }

            if (info.assetType != Type.Place && info.assetType != Type.Animation && info.assetType != Type.Model)
                canUpload = false;

            if (!canUpload)
                throw new RobloxException(403, 0, "Unauthorized");

            lock (pendingAssetUploadsMux)
            {
                if (pendingAssetUploads >= 2)
                    throw new RobloxException(429, 0, "TooManyRequests");
                pendingAssetUploads++;
            }
            try
            {
                using var placeStream = await GetRequestBodyAsMemoryStream();

                placeStream.Position = 0;
                using var validationStream = new MemoryStream();
                await placeStream.CopyToAsync(validationStream);
                validationStream.Position = 0;

                var vr = services.assets.ValidateAssetFile(validationStream, info.assetType);
                if (!vr.Ok)
                    throw new RobloxException(400, 0, vr.Detail ?? "BadRequest");

                placeStream.Position = 0;

                await services.assets.CreateAssetVersion(placeId, userId, placeStream);

            }
            finally
            {
                lock (pendingAssetUploadsMux)
                {
                    pendingAssetUploads--;
                }

            }
            return new
            {
                success = true,
            };
        }
    }
}