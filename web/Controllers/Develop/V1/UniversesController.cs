using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Games;
using Aisaka.Services.Exceptions;
using Aisaka.Models;
using Aisaka.Models.Db;
using Aisaka.Models.Assets;
using Aisaka.Models.Universes;
using Aisaka.Services.App.FeatureFlags;

namespace Aisaka.Web.Controllers.Develop
{
    [ApiController]
    [Route("/v1")]
    [Host("develop.caelus.lol")]
    public class UniversesControllerV1 : ControllerBase
    {
        [HttpPatch("universes/{universeId:long}/max-player-count")]
        public async Task SetMaxPlayerCount(long universeId, [Required, FromBody] SetMaxPlayerCountRequest request)
        {
            var place = await services.games.GetRootPlaceId(universeId);
            await services.assets.ValidatePermissions(place, safeUserSession.userId);
            await services.games.SetMaxPlayerCount(place, request.maxPlayers);
        }

        [HttpPatch("universes/{universeId:long}/morph-type")]
        public async Task SetMorphType(long universeId, [Required, FromBody] SetMorphTypeRequest request)
        {
            var place = await services.games.GetRootPlaceId(universeId);
            await services.assets.ValidatePermissions(place, safeUserSession.userId);
            await services.games.SetMorphType(place, request.morphType);
        }

        [HttpPost("universes/{universeId:long}/shutdown-all-servers")]
        public async Task ShutdownAllServers(long universeId)
        {
            var place = await services.games.GetRootPlaceId(universeId);
            await services.assets.ValidatePermissions(place, safeUserSession.userId);
            await services.gameServer.ShutDownAllServersForPlace(place);
        }

        [HttpGet("universes/{universeId}/configuration")]
        public async Task<dynamic> GetUniverseConfiguration(long universeId)
        {
            var uni = (await services.games.MultiGetUniverseInfo(new[] { universeId })).FirstOrDefault();
            List<string> playableDevices = new List<string>
            {
                "Computer",
                "Phone",
                "Tablet",
                "Console",
                "VR"
            };
            if (uni == null)
                throw new RecordNotFoundException();
            var result = new
            {
                allowPrivateServers = false,
                privateServerPrice = 0,
                id = universeId,
                name = uni.name,
                universeAvatarType = uni.universeAvatarType,
                universeScaleType = "AllScales",
                universeAnimationType = "PlayerChoice",
                universeCollisionType = R15CollisionType.OuterBox.ToString(),
                universeBodyType = "Standard",
                universeJointPositioningType = "ArtistIntent",
                universeAvatarMinScales = new
                {
                    height = 0.90,
                    width = 0.70,
                    head = 0.90,
                    depth = 0.70,
                    proportion = 0,
                    bodyType = 0,
                },
                universeAvatarMaxScales = new
                {
                    height = 1.05,
                    width = 1,
                    head = 1,
                    depth = 1,
                    proportion = 1,
                    bodyType = 1,
                },
                isActive = true,
                isArchived = false,
                isFriendsOnly = false,
                genre = uni.genre,
                playableDevices = playableDevices,
                permissions = new
                {
                    HttpEnabled = true,
                    IsThirdPartyTeleportAllowed = true,
                    IsThirdPartyAssetAllowed = true,
                    IsThirdPartyPurchaseAllowed = true,
                },
                isForSale = false,
                price = 0,
                studioAccessToApisAllowed = true,
                isStudioAccessToApisAllowed = true,
                privacyType = PrivacyType.Public,
                optInRegions = new string[] { },
            };
            return result;
        }

        [HttpGet("search/universes")]
        public async Task<dynamic> SearchUniverse(string q, int limit = 10, SortOrder sortOrder = SortOrder.Asc, string? cursor = null)
        {
            if (limit is > 100 or < 1) limit = 10;
            int offset = int.Parse(cursor ?? "0");
            if (q.Contains("Team"))
            {
                var result = await services.games.GetEditableUniversesForUser(safeUserSession.userId);
                return new
                {
                    previousPageCursor = (string?)null,
                    nextPageCursor = (string?)null,
                    data = result.Select(c =>
                    {
                        return new
                        {
                            id = c.id,
                            name = c.name,
                            description = c.description,
                            isArchived = false,
                            rootPlaceId = c.rootPlaceId,
                            isActive = true,
                            privacyType = PrivacyType.Public,
                            creatorType = c.creator.type,
                            creatorTargetId = c.creatorId,
                            creatorName = c.creatorName,
                            created = c.created,
                            updated = c.updated
                        };
                    })
                };
            }
            else
            {
                var result =
                    (await services.games.GetGamesForTypeDevelop(CreatorType.User, safeUserSession.userId,
                        safeUserSession.username, limit, offset, sortOrder.ToString(), null)).ToList();
                return new RobloxCollectionPaginated<GamesForCreatorDevelop>()
                {
                    previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                    nextPageCursor = result.Count >= limit ? (offset + limit).ToString() : null,
                    data = result
                };
            }
        }

        [HttpPost("universes/{universeId:long}/thumbnails")]
        public async Task<dynamic> UploadUniverseThumbnail(long universeId, [FromForm(Name = "thumbnail")] IFormFile thumbnail)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.UploadContentEnabled);

            var rootPlaceId = await services.games.GetRootPlaceId(universeId);
            var placeInfo = (await services.games.MultiGetPlaceDetails(new[] { rootPlaceId })).First();
            await ValidateUniverseEditPermission(placeInfo);

            var thumbId = await services.assets.AddUniverseThumbnail(universeId, thumbnail.OpenReadStream());

            return new { success = true, thumbnailId = thumbId };
        }

        [HttpGet("universes/{universeId:long}/thumbnails")]
        public async Task<dynamic> GetUniverseThumbnails(long universeId)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.UploadContentEnabled);

            var rootPlaceId = await services.games.GetRootPlaceId(universeId);
            var placeInfo = (await services.games.MultiGetPlaceDetails(new[] { rootPlaceId })).First();
            await ValidateUniverseEditPermission(placeInfo);

            var thumbnails = await services.assets.ListUniverseThumbnails(universeId);
            return new { data = thumbnails };
        }

        [HttpDelete("universes/{universeId:long}/thumbnails/{thumbnailId:long}")]
        public async Task<dynamic> DeleteUniverseThumbnail(long universeId, long thumbnailId)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.UploadContentEnabled);

            var rootPlaceId = await services.games.GetRootPlaceId(universeId);
            var placeInfo = (await services.games.MultiGetPlaceDetails(new[] { rootPlaceId })).First();
            await ValidateUniverseEditPermission(placeInfo);

            await services.assets.DeleteUniverseThumbnail(universeId, thumbnailId);
            return new { success = true };
        }

        [HttpGet("universes/{universeId}/icon")]
        public dynamic GetUniverseIcon(long universeId) 
        {
            return new 
            {
                imageId = (int?)null,
                isApproved = true
            };
        }

        [HttpGet("universes/{universeId}")]
        public async Task<dynamic> UniverseInfo(long universeId) 
        {
            var uni = (await services.games.MultiGetUniverseInfo(new[] { universeId })).FirstOrDefault();
            if (uni == null)
                throw new RecordNotFoundException();
            var assetInfo = (await services.assets.MultiGetAssetDeveloperDetails(new[] { uni.rootPlaceId })).First();
            return new 
            {
                id = universeId,
                uni.name,
                uni.description,
                isArchived = false,
                uni.rootPlaceId,
                isActive = PrivacyType.Public,
                privacyType = PrivacyType.Public,
                creatorType = assetInfo.creator.type,
                creatorTargetId = uni.creatorId,
                uni.creatorName,
                uni.created,
                uni.updated
            };
        }

        [HttpGet("universes/{universeId}/configuration/vip-servers")]
        public async Task<dynamic> GetVipServerConfiguration(long universeId)
        {
            return new
            {
                isEnabled = false,
                price = (int?)null,
                activeServerCount = 0,
                activeSubscriptionsCount = 0

            };
        }

        private async Task ValidateUniverseEditPermission(PlaceEntry placeInfo)
        {
            if (placeInfo.builderType == CreatorType.User && placeInfo.builderId != safeUserSession.userId)
                throw new Aisaka.WebCore.Exceptions.ForbiddenException();

            if (placeInfo.builderType == CreatorType.Group)
            {
                var role = await services.groups.GetUserRoleInGroup(placeInfo.builderId, safeUserSession.userId);
                if (role.rank < 255)
                    throw new Aisaka.WebCore.Exceptions.ForbiddenException();
            }
        }
    }
}