using System.Security.Cryptography;
using Aisaka.Logging;

namespace Aisaka.Services
{
    /// <summary>
    /// Small helper extension to add manual icon upload functionality without touching the large AssetsService source file.
    /// This duplicates the minimal upload logic required to store files, validate and insert an asset_icon entry.
    /// </summary>
    public static class AssetsServiceManualIcon
    {
        public static async Task CreateManualGameIcon(this AssetsService service, long assetId, Stream thumbnailToUse, CancellationToken? cancellationToken = null)
        {
            // Validate image using existing public helper
            var validImage = await service.ValidateImage(thumbnailToUse);
            if (validImage == null)
            {
                Writer.Info(LogGroup.GameIconRender, "manual icon validation failed. assetId={0}", assetId);
                return;
            }

            if (!thumbnailToUse.CanRead)
            {
                Writer.Info(LogGroup.GameIconRender, "manual icon stream not readable. assetId={0}", assetId);
                return;
            }

            // Compute sha256 hash and write file to thumbnails directory with .png extension
            if (thumbnailToUse.CanSeek)
                thumbnailToUse.Position = 0;

            string plainHash;
            using (var sha256 = SHA256.Create())
            {
                var bin = await sha256.ComputeHashAsync(thumbnailToUse, cancellationToken ?? CancellationToken.None);
                plainHash = Convert.ToHexString(bin).ToLowerInvariant();
            }

            if (thumbnailToUse.CanSeek)
                thumbnailToUse.Position = 0;

            try
            {
                await Storage.FileStorage.PutIfAbsentAsync(Storage.StorageArea.Thumbnail, plainHash + ".png", thumbnailToUse);
            }
            catch (System.Exception e)
            {
                Writer.Info(LogGroup.GameIconRender, "failed to upload manual icon for asset {0}: {1}\n{2}", assetId, e.Message, e.StackTrace);
                throw;
            }

            // Square game icon only — game page thumbnails use universe_thumbnail (Roblox-style).
            await service.InsertOrReplaceIcon(assetId, plainHash, Models.Assets.ModerationStatus.AwaitingApproval);
        }
    }
}
