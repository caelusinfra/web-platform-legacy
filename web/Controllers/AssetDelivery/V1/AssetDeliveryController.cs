using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Aisaka.Services;
using Aisaka.Services.Exceptions;
using Aisaka.Dto.Assets;
using Aisaka.Libraries.Assets;
using Aisaka.WebCore.Exceptions;
using Aisaka.Libraries.RobloxApi;
using Aisaka.Models.Assets;
using Aisaka.Services.Storage;
using Type = Aisaka.Models.Assets.Type;
using ServiceProvider = Aisaka.Services.ServiceProvider;

namespace Aisaka.Web.Controllers.AssetDelivery
{
    [ApiController]
    [Route("/v1")]
    [Host("assetdelivery.caelus.lol")]
    public class AssetDeliveryControllerV1 : ControllerBase
    {
        private string GetAssetCacheKey(long id)
        {
            return "assets_cache:v1:" + id;
        }

        private async Task<string?> GetAssetInCacheById(long id)
        {
            return await Services.Cache.distributed.StringGetAsync(GetAssetCacheKey(id));
        }
        private async Task SetAssetInCacheById(long id, string location)
        {
            await Services.Cache.distributed.StringSetAsync(GetAssetCacheKey(id), location, TimeSpan.FromHours(1));
        }

        [HttpGet("asset"), DisableRateLimiting]
        public async Task<ActionResult> GetAssetById(long id, long? assetversionid = null)
        {
            // i delted the headers for funzies
            if (assetversionid != null)
            {
                id = (long)assetversionid;
            }

            var assetId = id;
            var invalidIdKey = "InvalidAssetIdForConversionV1:" + assetId;
            // Opt
            if (Services.Cache.distributed.StringGetMemory(invalidIdKey) != null)
                throw new RobloxException(400, 0, "Asset is invalid or does not exist");

            var isLoggedIn = userSession != null;

            AssetDeliveryInfo details;
            try
            {
                details = await services.assets.GetAssetDelivery(assetId);
            }
            catch (RecordNotFoundException)
            {
                try
                {
                    var ourId = await services.assets.GetAssetIdFromRobloxAssetId(assetId);
                    assetId = ourId;
                }
                catch (RecordNotFoundException)
                {

                    //Might regret removing migrator, but rn idc..

                    var location = await GetAssetInCacheById(id);
                    if (location is not null)
                    {
                        return Redirect(location);
                    }

                    // Now we request asset delivery for the asset with our roblox place id
                    var assetDelivery = await services.robloxApi.GetAssetById(id, 13822889);
                    if (assetDelivery?.location == null)
                    {
                        Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.AssetDelivery, $"[error] asset: {id} does not exist");
                        return NotFound(new {gay = true, assetDelivery = assetDelivery});
                    }
                    if (assetDelivery.assetTypeId == Type.Mesh)
                    {
                        string fileName = $"{assetDelivery.assetTypeId}_{id}.mesh";
                        string path = Path.Join(Aisaka.Configuration.StorageDirectory, "migrated_meshes", fileName);

                        if (!System.IO.File.Exists(path))
                        {
                            string directory = Path.GetDirectoryName(path);
                            if (!Directory.Exists(directory))
                            {
                                Directory.CreateDirectory(directory);
                            }

                            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.AssetDelivery, $"[info] Fetching mesh {id} from Roblox {assetDelivery?.location}");

                            using Stream rawMeshStream = await services.robloxApi.FetchAssetStreamAsync(assetDelivery?.location);
                            var rawBuffer = new MemoryStream();
                            await rawMeshStream.CopyToAsync(rawBuffer);
                            rawBuffer.Position = 0;

                            var meshMemoryStream = new MemoryStream();
                            if (rawBuffer.Length >= 2 && rawBuffer.ReadByte() == 0x1f && rawBuffer.ReadByte() == 0x8b)
                            {
                                rawBuffer.Position = 0;
                                using var decompressedMeshStream = new GZipStream(rawBuffer, CompressionMode.Decompress);
                                await decompressedMeshStream.CopyToAsync(meshMemoryStream);
                            }
                            else
                            {
                                rawBuffer.Position = 0;
                                await rawBuffer.CopyToAsync(meshMemoryStream);
                            }
                            meshMemoryStream.Position = 0;

                            if (services.assetsValidation.IsOkForDowngradingAndStoring(meshMemoryStream))
                            {
                                meshMemoryStream.Position = 0;
                                using Stream meshOutput = services.assetsValidation.ValidateAndDowngradeMeshFile(meshMemoryStream);

                                if (meshOutput.CanSeek)
                                {
                                    meshOutput.Position = 0;
                                }

                                using FileStream fileStream = System.IO.File.Create(path);
                                await meshOutput.CopyToAsync(fileStream);
                                await fileStream.FlushAsync();
                            }
                            else
                            {
                                await SetAssetInCacheById(id, assetDelivery.location);
                                return Redirect(assetDelivery.location);
                            }
                        }

                        return PhysicalFile(path, "application/octet-stream", fileName);
                    }

                    // Set the asset in cache
                    await SetAssetInCacheById(id, assetDelivery.location);

                    return Redirect(assetDelivery.location);
                }
                details = await services.assets.GetAssetDelivery(assetId);
            }
            if (details.moderationStatus != ModerationStatus.ReviewApproved && !isServer)
                throw new RobloxException(403, 0, "Asset not approved for requester");

            if (details.moderationStatus == ModerationStatus.Declined)
                throw new RobloxException(400, 0, "Asset is declined");
            string? contentHashToServe = null;
            switch (details.assetType)
            {
                // Special types
                case Aisaka.Models.Assets.Type.TeeShirt:
                    return new FileContentResult(Encoding.UTF8.GetBytes(ContentFormatters.GetTeeShirt(details.contentId)), "application/binary");
                case Models.Assets.Type.Shirt:
                    return new FileContentResult(Encoding.UTF8.GetBytes(ContentFormatters.GetShirt(details.contentId)), "application/binary");
                case Models.Assets.Type.Pants:
                    return new FileContentResult(Encoding.UTF8.GetBytes(ContentFormatters.GetPants(details.contentId)), "application/binary");
                // Types that require no authentication and aren't encrypted
                case Models.Assets.Type.Image:
                case Models.Assets.Type.Special:
                    contentHashToServe = details.contentUrl;
                    break;
                // Types that require no authentication
                case Models.Assets.Type.Audio:
                case Models.Assets.Type.Mesh:
                case Models.Assets.Type.Hat:
                case Models.Assets.Type.Model:
                case Models.Assets.Type.Decal:
                case Models.Assets.Type.Head:
                case Models.Assets.Type.Face:
                case Models.Assets.Type.Gear:
                case Models.Assets.Type.Badge:
                case Models.Assets.Type.Animation:
                case Models.Assets.Type.Torso:
                case Models.Assets.Type.RightArm:
                case Models.Assets.Type.LeftArm:
                case Models.Assets.Type.RightLeg:
                case Models.Assets.Type.LeftLeg:
                case Models.Assets.Type.Package:
                case Models.Assets.Type.GamePass:
                case Models.Assets.Type.Plugin: // TODO: do plugins need auth?
                case Models.Assets.Type.MeshPart:
                case Models.Assets.Type.HairAccessory:
                case Models.Assets.Type.FaceAccessory:
                case Models.Assets.Type.NeckAccessory:
                case Models.Assets.Type.ShoulderAccessory:
                case Models.Assets.Type.FrontAccessory:
                case Models.Assets.Type.BackAccessory:
                case Models.Assets.Type.WaistAccessory:
                case Models.Assets.Type.ClimbAnimation:
                case Models.Assets.Type.DeathAnimation:
                case Models.Assets.Type.FallAnimation:
                case Models.Assets.Type.IdleAnimation:
                case Models.Assets.Type.JumpAnimation:
                case Models.Assets.Type.RunAnimation:
                case Models.Assets.Type.SwimAnimation:
                case Models.Assets.Type.WalkAnimation:
                case Models.Assets.Type.PoseAnimation:
                case Models.Assets.Type.SolidModel:
                case Models.Assets.Type.EmoteAnimation: // I think this is needed?
                    if (details.contentUrl is null)
                        throw new RobloxException(400, 0, "BadRequest"); // todo: should we log this?
                    contentHashToServe = details.contentUrl;
                    break;
                default:
                    // anything else requires auth
                    var ok = false;
                    if (isServer)
                    {
                        var placeIdHeader = Request.Headers["roblox-place-id"].ToString();
                        long placeId = 0;
                        if (!string.IsNullOrEmpty(placeIdHeader))
                        {
                            try
                            {
                                placeId = long.Parse(Request.Headers["roblox-place-id"].ToString());
                            }
                            catch (FormatException)
                            {
                                // Ignore
                            }
                        }
                        // if rcc is trying to access current place, allow through
                        ok = (placeId == assetId);
                        // If game server is trying to load a new place (current placeId is empty), then allow it
                        if (!ok && details.assetType == Models.Assets.Type.Place && placeId == 0)
                        {
                            // Game server is trying to load, so allow it
                            ok = true;
                        }
                        // If rcc is making the request, but it's not for a place, validate the request:
                        if (!ok)
                        {
                            // Check permissions
                            var placeDetails = await services.assets.GetAssetCatalogInfo(placeId);
                            if (placeDetails.creatorType == details.creatorType &&
                                placeDetails.creatorTargetId == details.creatorTargetId)
                            {
                                // We are authorized
                                ok = true;
                            }
                        }
                    }
                    else
                    {
                        // It's not RCC making the request. are we authorized?
                        if (userSession != null)
                        {
                            // Use current user as access check
                            ok = await services.assets.CanUserModifyItem(assetId, userSession.userId);
                            if (!ok)
                            {
                                // Note that all users have access to "Roblox"'s content for legacy reasons
                                ok = (details.creatorType == CreatorType.User && details.creatorTargetId == 1);
                            }

#if DEBUG
                            if (await services.users.IsUserStaff(userSession.userId))
                            {
                                ok = true;
                            }
#endif
                        }
                    }

                    if (ok && details.contentUrl != null)
                    {
                        contentHashToServe = details.contentUrl;
                    }

                    break;
            }

            if (contentHashToServe != null)
            {
                return Redirect(CdnUrls.Asset(contentHashToServe));
            }

            throw new BadRequestException();
        }

        [HttpPost("assets/batch"), DisableRateLimiting]
        public async Task<IActionResult> AssetBatch([FromBody] List<BatchAssetRequest> request)
        {
            // validate input
            if (request == null || request.Count == 0)
            {
                // return empty list to match expected contract
                return Content(JsonSerializer.Serialize(new List<AssetDeliveryV1BatchResponse>()), "application/json");
            }

            List<AssetDeliveryV1BatchResponse> assets = new List<AssetDeliveryV1BatchResponse>();

            var details = await services.assets.MultiGetInfoById(request.Select(a => a.assetId));
            var existingAssetIds = details.Select(d => d.id).ToList();

            assets.AddRange(details.SelectMany(d =>
            {
                var matchingRequests = request.Where(r => r.assetId == d.id);
                return matchingRequests.Select(req =>
                {
                    var requestId = req?.requestId ?? Guid.NewGuid().ToString();
                    return CreateAssetResponse(d.assetType, requestId, $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset/?id={d.id}");
                });
            }));

            var robloxAssetRequest = request.Where(r => !existingAssetIds.Contains(r.assetId)).ToList();
            if (robloxAssetRequest.Count > 0)
            {
                
                using var robloxAssetService = ServiceProvider.GetOrCreate<RobloxAssetService>();
                var robloxAssets = await robloxAssetService.GetAssetsInBulk(robloxAssetRequest, 1818);
                assets.AddRange(robloxAssets);
            }

            return Content(JsonSerializer.Serialize<List<AssetDeliveryV1BatchResponse>>(assets), "application/json");
        }
        private static AssetDeliveryV1BatchResponse CreateAssetResponse(Type assetType, string requestId, string? location)
        {
            return new AssetDeliveryV1BatchResponse
            {
                location = location,
                requestId = requestId,
                IsHashDynamic = false,
                IsCopyrightProtected = false,
                isArchived = false,
                assetTypeId = (int)assetType
            };
        }
    }
}
