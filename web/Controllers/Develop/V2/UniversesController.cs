using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Games;
using Aisaka.Services.Exceptions;
using Aisaka.Models.Universes;
using Aisaka.Dto.Universe.Requests;

namespace Aisaka.Web.Controllers.Develop
{
    [ApiController]
    [Route("/v2/universes")]
    [Host("develop.caelus.lol")]
    public class UniversesControllerV2 : ControllerBase
    {
        [HttpGet("{universeId}/configuration")]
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

        [HttpPatch("{universeId:long}/configuration")]
        public async Task<dynamic> SetUniverseConfiguration(long universeId, [FromBody] UniverseConfigurationRequest config)
        {
            long placeId = await services.games.GetRootPlaceId(universeId);
            await services.assets.ValidatePermissions(placeId, safeUserSession.userId);

            var assetInfo = (await services.assets.MultiGetAssetDeveloperDetails(new[] { placeId })).First();
           
            if (config.Name != string.Empty)
            {
                await services.assets.UpdateAsset(placeId, assetInfo.description, config.Name, assetInfo.genres.First(),
                    assetInfo.isCopyingAllowed, assetInfo.enableComments);
            }

            if (config.Description != string.Empty)
            {
                await services.assets.UpdateAsset(placeId, config.Description, assetInfo.name, assetInfo.genres.First(),
                    assetInfo.isCopyingAllowed, assetInfo.enableComments);
            }

            return new {};
        }

        [HttpGet("{universeId:long}/permissions")]
        public async Task<dynamic> GetUniversePermissions(long universeId)
        {
            await services.games.CanManageUniverse(safeUserSession.userId, universeId);

            var permissions = await services.games.GetPermissions(universeId);
            var userIds = permissions.Select(p => p.user_id).Distinct().ToList();

            var users = (await services.users.MultiGetUsersById(userIds))
                .GroupBy(u => u.id)
                .ToDictionary(g => g.Key, g => g.First().name);

            var formattedData = permissions
                .GroupBy(p => p.user_id)
                .Select(g => 
                {
                    var userList = g.ToList();
                    var allowedPermissions = string.Join(",", userList.Select(p => p.permission).Distinct());
                    
                    var userName = users.ContainsKey(g.Key) ? users[g.Key] : "Unknown";

                    return new
                    {
                        userId = g.Key,
                        userName = userName,
                        action = userList.First().permission,
                        allowedPermissions = allowedPermissions
                    };
                })
                .ToList();

            return new
            {
                data = formattedData
            };
        }

        [HttpGet("{universeId:long}/places")]
        public async Task<dynamic> GetUniversePlaces(long universeId, [FromQuery] int pageCursor = 0, [FromQuery] int pageSize = 10)
        {
            if (pageSize is > 100 or < 1) pageSize = 10;
            var result = (await services.games.GetUniversePlaces(universeId, pageCursor, pageSize)).ToList();
            return new
            {
                data = result,
                previousPageCursor = pageCursor > 0 ? (pageCursor - pageSize).ToString() : null,
                nextPageCursor = result.Count >= pageSize ? (pageCursor + pageSize).ToString() : null,
            };
        }
    }
}