using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Assets;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models.Assets;
using Aisaka.Models.Groups;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services.Exceptions;
using Aisaka.Web.WebsiteModels.Catalog;
using System.ComponentModel.DataAnnotations;
using NetCord.Rest;
using NetCord;
using Aisaka.Web.Discord;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/develop")]
    [Host("www.caelus.lol")]
    public class DevelopController : ControllerBase
    {
        private static readonly List<Models.Assets.Type> AllowedAssetTypes = new()
        {
            // Allow uploading Animation assets from the regular develop/upload endpoint
            Models.Assets.Type.Animation,
            Models.Assets.Type.Audio,
            Models.Assets.Type.TeeShirt,
            Models.Assets.Type.Shirt,
            Models.Assets.Type.Pants,
            Models.Assets.Type.Image,
            Models.Assets.Type.Badge,
        };

        private static int pendingAssetUploads { get; set; } = 0;
        private static readonly Mutex pendingAssetUploadsMux = new();
        private static readonly SemaphoreSlim pendingAssetUploadsSlim = new(1, 1);

        [HttpPost("upload-version")]
        public async Task UploadVersion([Required, FromForm] UploadAssetVersionRequest request)
        {
            var info = await services.assets.GetAssetCatalogInfo(request.assetId);
            var canUpload = await services.assets.CanUserModifyItem(info.id, safeUserSession.userId);

            // You can only upload place files right now
            if (info.assetType != Models.Assets.Type.Place)
            {
                canUpload = false;
            }

            if (canUpload == false)
                throw new RobloxException(403, 0, "Unauthorized");

            lock (pendingAssetUploadsMux)
            {
                if (pendingAssetUploads >= 2)
                    throw new RobloxException(429, 0, "TooManyRequests");
                pendingAssetUploads++;
            }

            try
            {
                await using var uploadStream = request.file.OpenReadStream();
                var vr = services.assets.ValidateAssetFile(uploadStream, Models.Assets.Type.Place);
                if (!vr.Ok)
                    throw new RobloxException(400, 0, vr.Detail ?? "The asset file doesn't look correct. Please try again.");
                uploadStream.Position = 0;

                await services.assets.CreateAssetVersion(request.assetId, safeUserSession.userId, uploadStream);
                // Render in the background
                services.assets.RenderAsset(request.assetId, info.assetType);
            }
            finally
            {
                lock (pendingAssetUploadsMux)
                {
                    pendingAssetUploads--;
                }
            }
        }

        [HttpPost("upload")]
        public async Task<CreateResponse> UploadItem([Required, FromForm] UploadAssetRequest request)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.UploadContentEnabled);
            if (!await PassesDiscordLinkGate(safeUserSession.userId))
                throw new RobloxException(403, 0, "Please link your Discord account to upload items.");

            if (!AllowedAssetTypes.Contains(request.assetType) || userSession == null) throw new BadRequestException();
            // flood check Start
            // 1 attempt every 5 seconds per user
            await services.cooldown.TryCooldownCheck("Develop:Upload:StartUserId:" + userSession.userId, TimeSpan.FromSeconds(5));
            // IP flood check too! same limit as userId for now
            await services.cooldown.TryCooldownCheck("Develop:Upload:StartIp:" + GetIP(), TimeSpan.FromSeconds(5));
            // 5 uploads per 10 minutes per user
            if (!await services.cooldown.TryIncrementBucketCooldown($"Develop:Upload:Bucket:{userSession.userId}", 5, TimeSpan.FromMinutes(10)))
                throw new RobloxException(429, 0, "You are uploading too many items. Try again later.");

            var isClothing = request.assetType is Models.Assets.Type.Shirt or Models.Assets.Type.Pants or Models.Assets.Type.TeeShirt;
            var isAudio = request.assetType is Models.Assets.Type.Audio;
            var isImage = request.assetType is Models.Assets.Type.Image;
            var isBadge = request.assetType is Models.Assets.Type.Badge;

            var isAnimation = request.assetType is Models.Assets.Type.Animation;
            if (!isClothing && !isAudio && !isImage && !isAnimation && !isBadge)
                throw new RobloxException(400, 0, "Endpoint does not support this assetType: " + request.assetType);

            // Limit of 50 assets globally pending approval before failure
            var pendingAssets = await services.assets.CountAssetsPendingApproval();
            if (pendingAssets >= 250)
            {
                Aisaka.Metrics.UserMetrics.ReportGlobalPendingAssetsFloodCheckReached(userSession.userId);
                throw new RobloxException(400, 0, "There are too many pending items. Try again in a few minutes.");
            }

            var groupId = request.groupId == null ? 0 : request.groupId.Value;
            var creatorType = groupId == 0 ? CreatorType.User : CreatorType.Group;
            var creatorId = creatorType == CreatorType.User ? userSession.userId : groupId;
            // check perms
            if (creatorType == CreatorType.Group)
            {
                var hasPermission = await services.groups.DoesUserHavePermission(userSession.userId, groupId,
                    GroupPermission.CreateItems);
                if (!hasPermission)
                    throw new RobloxException(401, 0, "Unauthorized");
            }

            // Limit of 10 pending assets per user/group
            if (groupId == 0)
            {
                var myPendingItems =
                    await services.assets.CountAssetsByCreatorPendingApproval(userSession.userId, CreatorType.User);
                if (myPendingItems >= 20)
                {
                    Aisaka.Metrics.UserMetrics.ReportPendingAssetsFloodCheckReached(userSession.userId);
                    throw new RobloxException(409, 0,
                        "You have uploaded too many items in a short period of time. Wait a few minutes and try again.");
                }
            }
            else
            {
                var myPendingItems =
                    await services.assets.CountAssetsByCreatorPendingApproval(groupId, CreatorType.Group);
                if (myPendingItems >= 20)
                {
                    Aisaka.Metrics.UserMetrics.ReportPendingAssetsFloodCheckReached(userSession.userId);
                    throw new RobloxException(409, 0, "You have uploaded too many items in a short period of time. Wait a few minutes and try again.");
                }
            }
            // Global max of 5 pending asset uploads. To prevent people spamming stuff from a million IPs and accounts.
            // Note that this is not distributed right now, it's just local per server.
            await pendingAssetUploadsSlim.WaitAsync();
            try
            {
                if (pendingAssetUploads >= 5)
                {
                    Aisaka.Metrics.UserMetrics.ReportGlobalUploadsFloodcheckReached(userSession.userId);
                    throw new RobloxException(409, 0, "There are too many pending assets at this time. Try again in a few minutes.");
                }
                pendingAssetUploads++;
            }
            finally
            {
                pendingAssetUploadsSlim.Release();
            }
            try
            {
                // Enforce animation-specific daily upload limit and size cap
                if (isAnimation)
                {
                    var since = DateTime.UtcNow.Subtract(TimeSpan.FromDays(1));
                    long recentUploads;
                    if (groupId == 0)
                        recentUploads = await services.assets.CountAssetsCreatedByCreatorSince(userSession.userId, CreatorType.User, since);
                    else
                        recentUploads = await services.assets.CountAssetsCreatedByCreatorSince(groupId, CreatorType.Group, since);

                    if (recentUploads >= 30)
                    {
                        Aisaka.Metrics.UserMetrics.ReportPendingAssetsFloodCheckReached(userSession.userId);
                        throw new RobloxException(409, 0, "You have uploaded too many animations in the last 24 hours.");
                    }

                    if (request.file == null)
                        throw new RobloxException(400, 0, "No file specified");

                    if (request.file.Length > 5 * 1024 * 1024)
                        throw new RobloxException(400, 0, "File too large. Maximum allowed is 5 MB");
                }

                if (isClothing)
                {
                    var stream = request.file.OpenReadStream();
                    var pictureData = await services.assets.ValidateClothing(stream, request.assetType);
                    stream.Position = 0;
                    if (pictureData == null)
                        throw new BadRequestException(0, "Invalid image file");
                    await using var cleanImage = await services.assets.CleanImage(stream);
                    if (cleanImage == null)
                        throw new BadRequestException(0, "Invalid image file");
                    // create the texture
                    var imageAsset = await services.assets.CreateAsset(request.file.FileName, request.assetType + " Image",
                        userSession.userId, creatorType, creatorId, cleanImage, Models.Assets.Type.Image,
                        Genre.All,
                        ModerationStatus.AwaitingApproval);
                    // info
                    cleanImage.Position = 0;
                    await services.assets.InsertOrUpdateAssetVersionMetadataImage(imageAsset.assetVersionId, (int)cleanImage.Length,
                        pictureData.width, pictureData.height, pictureData.imageFormat,
                        await services.assets.GenerateImageHash(cleanImage));
                    // create the asset
                    var asset = await services.assets.CreateAsset(request.name, null, userSession.userId, creatorType, creatorId, null, request.assetType, Genre.All, imageAsset.moderationStatus, default,
                        default, default, default, imageAsset.assetId);
                    // give asset to user
                    await services.users.CreateUserAsset(userSession.userId, asset.assetId);
                    return asset;
                }
                else if (isImage)
                {
                    var stream = request.file.OpenReadStream();
                    var pictureData = await services.assets.ValidateImage(stream);
                    if (pictureData == null)
                        throw new BadRequestException(0, "Invalid image file");
                    var ok = await services.assets.IsAudioValid(stream);
                    if (ok == AudioValidation.Ok)
                    {
                        throw new BadRequestException(0, "Invalid image file");
                    }
                    stream.Position = 0;
                    await using var cleanImage = await services.assets.CleanImage(stream);
                    if (cleanImage == null)
                        throw new BadRequestException(0, "Invalid image file");
                    // create the texture
                    var imageAsset = await services.assets.CreateAsset(request.name, "Image",
                        userSession.userId, creatorType, creatorId, cleanImage, Models.Assets.Type.Image,
                        Genre.All,
                        ModerationStatus.AwaitingApproval);
                    cleanImage.Position = 0;
                    await services.assets.InsertOrUpdateAssetVersionMetadataImage(imageAsset.assetVersionId, (int)cleanImage.Length,
                        pictureData.width, pictureData.height, pictureData.imageFormat,
                        await services.assets.GenerateImageHash(cleanImage));

                    return imageAsset;
                }
                else if (isBadge)
                {
                    if (request.universeId is null)
                        throw new BadRequestException(0, "Universe ID is required");

                    var universeId = request.universeId.Value;
                    var universe = (await services.games.MultiGetUniverseInfo(new[] { universeId })).FirstOrDefault();
                    if (universe == null)
                        throw new BadRequestException(0, "Invalid universe");

                    await services.assets.ValidatePermissions(universe.rootPlaceId, userSession.userId);

                    var stream = request.file.OpenReadStream();
                    var pictureData = await services.assets.ValidateImage(stream);
                    if (pictureData == null)
                        throw new BadRequestException(0, "Invalid image file");

                    var badgeCount = await services.games.GetUniverseBadgeCount(universeId);
                    if (badgeCount >= 500)
                        throw new BadRequestException(0, "This universe has too many badges");

                    stream.Position = 0;
                    await using var cleanImage = await services.assets.CleanImage(stream);
                    if (cleanImage == null)
                        throw new BadRequestException(0, "Invalid image file");

                    var badgeAsset = await services.assets.CreateAsset(request.name, request.description,
                        userSession.userId, creatorType, creatorId, cleanImage, Models.Assets.Type.Badge,
                        Genre.All,
                        ModerationStatus.AwaitingApproval);
                    await services.assets.InsertOrUpdateAssetVersionMetadataImage(badgeAsset.assetVersionId, (int)cleanImage.Length,
                        420, 420, pictureData.imageFormat,
                        await services.assets.GenerateImageHash(cleanImage));
                    await services.assets.CreateBadgeAsset(badgeAsset.assetId, universeId);
                    await services.assets.UpdateAssetMarketInfo(badgeAsset.assetId, false, false, false, null, null);

                    return badgeAsset;
                }
                else if (isAnimation)
                {
                    var stream = request.file.OpenReadStream();
                    var vr = services.assets.ValidateAssetFile(stream, request.assetType);
                    stream.Position = 0;
                    if (!vr.Ok) throw new BadRequestException(0, vr.Detail ?? "Invalid animation file");

                    // Animations go through moderation like other assets
                    var asset = await services.assets.CreateAsset(request.name, null, userSession.userId, creatorType, creatorId, stream, request.assetType, Genre.All, ModerationStatus.AwaitingApproval);

                    // Don't trigger thumbnail generation - animations use a static icon
                    // services.assets.RenderAsset(asset.assetId, request.assetType);

                    return asset;
                }
                else if (isAudio)
                {
                    // check if has enough
                    var balance = await services.economy.GetBalance(creatorType, creatorId);
                    if (balance.robux < 15)
                        throw new BadRequestException(0, "Not enough Robux for purchase");
                    // validate auto
                    var stream = request.file.OpenReadStream();
                    var ok = await services.assets.IsAudioValid(stream);
                    if (ok != AudioValidation.Ok)
                    {
                        throw new BadRequestException(0, "Bad audio file. Error = " + ok.ToString());
                    }
                    stream.Position = 0;
                    // NO MORE BYPASSES WOOHOO
                    await using var oggStream = await services.assets.ConvertToOgg(stream);
                    if (oggStream == null)
                        throw new BadRequestException(0, "Bad audio file (null stream).");
                    // charge
                    await services.economy.ChargeForAudioUpload(creatorType, creatorId);
                    // create item
                    var asset = await services.assets.CreateAsset(request.name, null, userSession.userId, CreatorType.User,
                        userSession.userId, oggStream, Models.Assets.Type.Audio, Genre.All, ModerationStatus.AwaitingApproval);
                    return asset;
                }

                throw new BadRequestException(0, "Invalid assetType");
            }
            finally
            {
                await pendingAssetUploadsSlim.WaitAsync();
                try
                {
                    pendingAssetUploads--;
                }
                finally
                {
                    pendingAssetUploadsSlim.Release();
                }
            }
        }



    }
}
