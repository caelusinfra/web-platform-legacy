using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Aisaka.Dto.Avatar;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models.Avatar;
using Aisaka.Services;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.WebsiteModels;
using ServiceProvider = Aisaka.Services.ServiceProvider;
using System.Reflection;

namespace Aisaka.Web.Controllers.Avatar
{
    [ApiController]
    [Route("/v1")]
    [Host("avatar.caelus.lol")]
    public class AvatarControllerV1 : ControllerBase
    {
        private void FeatureCheck()
        {
            FeatureFlags.FeatureCheck(FeatureFlag.AvatarsEnabled);
        }

        private void AttemptScheduleRender(bool forceRedraw = false)
        {
            var userId = safeUserSession.userId;
            using (var cache = ServiceProvider.GetOrCreate<AvatarCache>())
            {
                if (!cache.AttemptScheduleRender(userId)) return;
            }


            Task.Run(async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(2));

                using var cache = ServiceProvider.GetOrCreate<AvatarCache>();
                try
                {
                    AvatarType? rigType = (AvatarType?)await services.avatar.GetAvatarType(userId);
                    using var avatarService = ServiceProvider.GetOrCreate<AvatarService>();
                    var assetIds = await cache.GetPendingAssets(userId);
                    var newColors = await cache.GetColors(userId);
                    await avatarService.RedrawAvatar(userId, assetIds, newColors, rigType, forceRedraw);
                }
                catch (Exception e)
                {
                    Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.AvatarRenderThumb, "Background render failed: {0}\n{1}", e.Message, e.StackTrace);
                }
                finally
                {
                    cache.UnscheduleRender(userId);
                }
            });
        }

        [HttpGet("avatar")]
        public async Task<dynamic> GetMyAvatar()
        {
            return await AvatarResponse.Build(safeUserSession.userId, services.avatar, services.assets);
        }

        [HttpGet("avatar/metadata")]
        public dynamic GetAvatarMetadata()
        {
            return new
            {
                enableDefaultClothingMessage = false,
                isAvatarScaleEmbeddedInTab = true,
                isBodyTypeScaleOutOfTab = true,
                scaleHeightIncrement = 0.05,
                scaleWidthIncrement = 0.05,
                scaleHeadIncrement = 0.05,
                scaleProportionIncrement = 0.05,
                scaleBodyTypeIncrement = 0.05,
                supportProportionAndBodyType = true,
                showDefaultClothingMessageOnPageLoad = false,
                areThreeDeeThumbsEnabled = true,
            };
        }

        [HttpPost("avatar/redraw-thumbnail")]
        public void RequestRedrawAvatar()
        {
            FeatureCheck();
            AttemptScheduleRender(true);
        }

        [HttpPost("avatar/set-wearing-assets")]
        public async Task SetWornAssets([Required, FromBody] SetWearingAssetsRequest request)
        {
            FeatureCheck();
        
            var currentlyWorn = (await services.avatar.GetWornAssets(safeUserSession.userId)).ToList();
            var newAssetIds = request.assetIds.ToList();
            var changedAssetIds = currentlyWorn.Except(newAssetIds).Concat(newAssetIds.Except(currentlyWorn)).ToList();
            using var cache = ServiceProvider.GetOrCreate<AvatarCache>();
            await cache.SetPendingAssets(safeUserSession.userId, request.assetIds);
            
            AttemptScheduleRender();
        }

        [HttpPost("avatar/set-body-colors")]
        public async Task SetBodyColors([Required, FromBody] SetColorsRequest colors)
        {
            FeatureCheck();

            using var cache = ServiceProvider.GetOrCreate<AvatarCache>();
            await cache.SetColors(safeUserSession.userId, colors);

            AttemptScheduleRender();
        }

        [HttpPost("avatar/set-player-avatar-type")]
        public async Task SetBodyRigType([FromBody] SetAvatarTypeRequest? request)
        {
            FeatureCheck();

            if (request == null)
                throw new BadRequestException(0, "Request body is required");

            if (!ModelState.IsValid)
            {
                var errors = string.Join(", ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(s => !string.IsNullOrEmpty(s)));
                throw new BadRequestException(0, "Invalid request: " + (string.IsNullOrEmpty(errors) ? "model state invalid" : errors));
            }

            if (!Enum.IsDefined(typeof(AvatarType), request.playerAvatarType))
                throw new BadRequestException(0, "Invalid player avatar type");

            await services.avatar.UpdateRigType(request.playerAvatarType, safeUserSession.userId);
            AttemptScheduleRender();
        }

        [HttpPost("avatar/set-scales")]
        public async Task SetBodyScales([Required, FromBody] BodyScales request)
        {
            // depth is not a user-facing setting - it's always derived from width to match
            // Roblox behavior (no "lengthened from the top" avatars). Normalize before validating
            // so any stale depth value the client echoes back can't trip the validator.
            request.depth = request.width;

            if (!services.avatar.AreScalesValid(request) && safeUserSession.userId is not (68 or 3))
                throw new BadRequestException(0, "One or more scales are out of bounds.");

            await services.avatar.UpdateBodyScales(request, safeUserSession.userId);
            AttemptScheduleRender();
        }

        [HttpPost("avatar/assets/{assetId:long}/wear")]
        public async Task WearAsset([Required] long assetId)
        {
            FeatureCheck();
            var currentlyWorn = (await services.avatar.GetWornAssets(safeUserSession.userId)).ToList();
            if (!currentlyWorn.Contains(assetId))
            {
                currentlyWorn.Add(assetId);
            }

            using var cache = ServiceProvider.GetOrCreate<AvatarCache>();
            await cache.SetPendingAssets(safeUserSession.userId, currentlyWorn);

            AttemptScheduleRender();
        }

        [HttpGet("recent-items/{recentType}/list")]
        public async Task<IActionResult> GetRecentItems([Required] string recentType)
        {
            FeatureCheck();
            var prop = typeof(AvatarService.AssetTypeGroups).GetProperty(recentType, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            int[]? assetTypes = prop?.GetValue(services.avatar.recentAssetTypes) as int[];
            if (assetTypes == null)
                return BadRequest("Bad Recent Type path parameter");

            var recent = (await services.avatar.GetRecentAvatarItems(safeUserSession.userId, assetTypes)).ToList();
            var multiGet = await services.assets.MultiGetInfoById(recent);
            return Ok(new
            {
                data = multiGet.Select(c => new
                {
                    id = c.id,
                    name = c.name,
                    type = "Asset",
                    assetType = new
                    {
                        id = (int)c.assetType,
                        name = c.assetType,
                    }
                })
            });
        }

        [HttpGet("avatar-rules")]
        public dynamic GetAvatarRules()
        {
            return new
            {
                playerAvatarTypes = Enum.GetNames<AvatarType>(),
                scales = new
                {
                    height = new
                    {
                        min = 0.9,
                        max = 1.05,
                        increment = 0.01,
                    },
                    width = new
                    {
                        min = 0.7,
                        max = 1.0,
                        increment = 0.01,
                    },
                    head = new
                    {
                        min = 0.95,
                        max = 1.0,
                        increment = 0.01,
                    },
                    proportion = new
                    {
                        min = 0.0,
                        max = 1.0,
                        increment = 0.01,
                    },
                    bodyType = new
                    {
                        min = 0.0,
                        max = 1.0,
                        increment = 0.01,
                    },
                },
                wearableAssetTypes = new List<dynamic>()
                {
                    new { maxNumber = 3, id = 8, name = "Hat" },
                    new { maxNumber = 1, id = 41, name = "Hair Accessory" },
                    new { maxNumber = 1, id = 42, name = "Face Accessory" },
                    new { maxNumber = 1, id = 43, name = "Neck Accessory" },
                    new { maxNumber = 1, id = 44, name = "Shoulder Accessory" },
                    new { maxNumber = 1, id = 45, name = "Front Accessory" },
                    new { maxNumber = 1, id = 46, name = "Back Accessory" },
                    new { maxNumber = 1, id = 47, name = "Waist Accessory" },
                    new { maxNumber = 1, id = 18, name = "Face" },
                    new { maxNumber = 1, id = 19, name = "Gear" },
                    new { maxNumber = 1, id = 17, name = "Head" },
                    new { maxNumber = 1, id = 29, name = "Left Arm" },
                    new { maxNumber = 1, id = 30, name = "Left Leg" },
                    new { maxNumber = 1, id = 12, name = "Pants" },
                    new { maxNumber = 1, id = 28, name = "Right Arm" },
                    new { maxNumber = 1, id = 31, name = "Right Leg" },
                    new { maxNumber = 1, id = 11, name = "Shirt" },
                    new { maxNumber = 1, id = 2, name = "T-Shirt" },
                    new { maxNumber = 1, id = 27, name = "Torso" },
                    new { maxNumber = 1, id = 48, name = "Climb Animation" },
                    new { maxNumber = 1, id = 49, name = "Death Animation" },
                    new { maxNumber = 1, id = 50, name = "Fall Animation" },
                    new { maxNumber = 1, id = 51, name = "Idle Animation" },
                    new { maxNumber = 1, id = 52, name = "Jump Animation" },
                    new { maxNumber = 1, id = 53, name = "Run Animation" },
                    new { maxNumber = 1, id = 54, name = "Swim Animation" },
                    new { maxNumber = 1, id = 55, name = "Walk Animation" },
                    new { maxNumber = 1, id = 56, name = "Pose Animation" },
                    new { maxNumber = 8, id = 61, name = "Emote" },
                },
                bodyColorsPalette = Aisaka.Models.Avatar.AvatarMetadata.GetColors(),
                basicBodyColorsPalette = new List<dynamic>()
                {
                  new { brickColorId = 364, hexColor = "#5A4C42", name = "Dark taupe" },
                    new { brickColorId = 217, hexColor = "#7C5C46", name = "Brown" },
                    new { brickColorId = 359, hexColor = "#AF9483", name = "Linen" },
                    new { brickColorId = 18, hexColor = "#CC8E69", name = "Nougat" },
                    new {
                        brickColorId = 125,
                        hexColor = "#EAB892",
                        name = "Light orange",
                    },
                    new { brickColorId = 361, hexColor = "#564236", name = "Dirt brown" },
                    new {
                        brickColorId = 192,
                        hexColor = "#694028",
                        name = "Reddish brown",
                    },
                    new { brickColorId = 351, hexColor = "#BC9B5D", name = "Cork" },
                    new { brickColorId = 352, hexColor = "#C7AC78", name = "Burlap" },
                    new { brickColorId = 5, hexColor = "#D7C59A", name = "Brick yellow" },
                    new { brickColorId = 153, hexColor = "#957977", name = "Sand red" },
                    new { brickColorId = 1007, hexColor = "#A34B4B", name = "Dusty Rose" },
                    new { brickColorId = 101, hexColor = "#DA867A", name = "Medium red" },
                    new {
                        brickColorId = 1025,
                        hexColor = "#FFC9C9",
                        name = "Pastel orange",
                    },
                    new {
                        brickColorId = 330,
                        hexColor = "#FF98DC",
                        name = "Carnation pink",
                    },
                    new { brickColorId = 135, hexColor = "#74869D", name = "Sand blue" },
                    new { brickColorId = 305, hexColor = "#527CAE", name = "Steel blue" },
                    new { brickColorId = 11, hexColor = "#80BBDC", name = "Pastel Blue" },
                    new {
                        brickColorId = 1026,
                        hexColor = "#B1A7FF",
                        name = "Pastel violet",
                    },
                    new { brickColorId = 321, hexColor = "#A75E9B", name = "Lilac" },
                    new {
                        brickColorId = 107,
                        hexColor = "#008F9C",
                        name = "Bright bluish green",
                    },
                    new { brickColorId = 310, hexColor = "#5B9A4C", name = "Shamrock" },
                    new { brickColorId = 317, hexColor = "#7C9C6B", name = "Moss" },
                    new { brickColorId = 29, hexColor = "#A1C48C", name = "Medium green" },
                    new {
                        brickColorId = 105,
                        hexColor = "#E29B40",
                        name = "Br. yellowish orange",
                    },
                    new {
                        brickColorId = 24,
                        hexColor = "#F5CD30",
                        name = "Bright yellow",
                    },
                    new {
                        brickColorId = 334,
                        hexColor = "#F8D96D",
                        name = "Daisy orange",
                    },
                    new {
                        brickColorId = 199,
                        hexColor = "#635F62",
                        name = "Dark stone grey",
                    },
                    new { brickColorId = 1002, hexColor = "#CDCDCD", name = "Mid gray" },
                    new {
                        brickColorId = 1001,
                        hexColor = "#F8F8F8",
                        name = "Institutional white",
                    },
                },
                minimumDeltaEBodyColorDifference = 11.4,
                defaultClothingAssetLists = new
                {
                    defaultShirtAssetIds = new List<long>() { 1, 2 },
                    defaultPantAssetIds = new List<long>() { 1, 2 },
                },
                bundlesEnabledForUser = false,
                emotesEnabledForUser = true,
            };
        }

        [HttpGet("avatar-fetch")]
        public async Task<ActionResult> CharacterFetch(long? placeId, long userId)
        {
            if (userId == 1000000 || userId == 1000001)
            {
                userId = 4;
            }
                
            List<long> accessoryVersionIds = new List<long>();
            List<long> equippedGearVersionIds = new List<long>();
            var wornAssets = await services.avatar.GetWornAssets(userId);
            var avatar = await AvatarResponse.Build(userId, services.avatar, services.assets);
            var assetInfo = await services.assets.MultiGetInfoById(wornAssets);

            var defaultAssetIdsToAdd = new List<long>();
            var hasPants = assetInfo.Any(a => a.assetType == Models.Assets.Type.Pants);
            var hasShirt = assetInfo.Any(a => a.assetType == Models.Assets.Type.Shirt);

            if (!hasPants)
            {
                defaultAssetIdsToAdd.Add(221891);
                if (!hasShirt)
                    defaultAssetIdsToAdd.Add(221889);
            }

            if (defaultAssetIdsToAdd.Count > 0)
            {
                wornAssets = wornAssets.Concat(defaultAssetIdsToAdd).ToList();
                assetInfo = await services.assets.MultiGetInfoById(wornAssets);
            }

            dynamic bodyColors = new
            {
                headColorId = avatar.bodyColors.headColorId,
                leftArmColorId = avatar.bodyColors.leftArmColorId,
                leftLegColorId = avatar.bodyColors.leftLegColorId,
                rightArmColorId = avatar.bodyColors.rightArmColorId,
                rightLegColorId = avatar.bodyColors.rightLegColorId,
                torsoColorId = avatar.bodyColors.torsoColorId,

                HeadColor = avatar.bodyColors.headColorId,
                LeftArmColor = avatar.bodyColors.leftArmColorId,
                LeftLegColor = avatar.bodyColors.leftLegColorId,
                RightArmColor = avatar.bodyColors.rightArmColorId,
                RightLegColor = avatar.bodyColors.rightLegColorId,
                TorsoColor = avatar.bodyColors.torsoColorId
            };
            // why the fuck are there capitalized and not capitalized, super ugly
            dynamic scales = new
            {
                avatar.scales.height,
                Height = avatar.scales.height,
                avatar.scales.width,
                Width = avatar.scales.width,
                avatar.scales.head,
                Head = avatar.scales.head,
                // depth is derived from width - never reported independently
                depth = avatar.scales.width,
                Depth = avatar.scales.width,
                avatar.scales.proportion,
                Proportion = avatar.scales.proportion,
                avatar.scales.bodyType,
                BodyType = avatar.scales.bodyType
            };

            equippedGearVersionIds.AddRange(assetInfo.Where(d => d.assetType == Models.Assets.Type.Gear).Select(d => d.id));
            accessoryVersionIds.AddRange(assetInfo.Where(d => d.assetType != Models.Assets.Type.Gear && placeId != 0).Select(d => d.id));
            if (placeId != 0)
            {
                equippedGearVersionIds = new List<long>();
            }
            int positionCounter = 1;
            var animationAssetIds = assetInfo
                .Where(c => c.assetType == Models.Assets.Type.RunAnimation
                        || c.assetType == Models.Assets.Type.JumpAnimation
                        || c.assetType == Models.Assets.Type.FallAnimation
                        || c.assetType == Models.Assets.Type.ClimbAnimation
                        || c.assetType == Models.Assets.Type.IdleAnimation
                        || c.assetType == Models.Assets.Type.WalkAnimation
                        || c.assetType == Models.Assets.Type.SwimAnimation)
                .GroupBy(c => c.assetType.ToString().Replace("Animation", "").ToLower())
                .ToDictionary(
                    g => g.Key,
                    g => g.First().id
                );

            var emoteAssetIds = assetInfo
                .Where(c => c.assetType == Models.Assets.Type.EmoteAnimation)
                .OrderBy(c => c.id)
                .Take(8)
                .Select((emote, index) => new
                {
                    assetId = emote.id,
                    assetName = emote.name,
                    position = index + 1
                })
                .ToList();

            var result = new
            {
                resolvedAvatarType = avatar.playerAvatarType.ToString(),
                accessoryVersionIds,
                equippedGearVersionIds,
                assetAndAssetTypeIds = assetInfo
                    .Where(c => !animationAssetIds.ContainsKey(c.assetType.ToString().Replace("Animation", "").ToLower()) && c.assetType != Models.Assets.Type.EmoteAnimation)
                    .Select(c => new
                    {
                        assetId = c.id,
                        assetTypeId = (int)c.assetType,
                    }),
                backpackGearVersionIds = equippedGearVersionIds,
                animationAssetIds = animationAssetIds,
                emotes = emoteAssetIds,
                playerAvatarType = avatar.playerAvatarType.ToString(),
                scales,
                bodyColors,
            };

            string jsonString = JsonConvert.SerializeObject(result);
            return Content(jsonString, "application/json");
        }

        [HttpGet("emotes")]
        public async Task<dynamic> GetEmotes([FromQuery] long? userId = null)
        {
            FeatureCheck();

            if (userId == null)
            {
                userId = safeUserSession?.userId;
            }

            if (userId == null)
            {
                return new { data = new object[] { } };
            }

            using var inventory = ServiceProvider.GetOrCreate<InventoryService>();

            // Get currently worn assets to find equipped emotes
            var wornAssets = (await services.avatar.GetWornAssets(userId.Value)).ToList();
            var wornInfo = (await services.assets.MultiGetInfoById(wornAssets))
                .Where(a => a.assetType == Models.Assets.Type.EmoteAnimation)
                .OrderBy(a => a.id) // Consistent ordering
                .Take(8) // Max 8 emotes
                .ToList();

            var emotesData = new List<object>();
            int position = 1;

            foreach (var emote in wornInfo)
            {
                emotesData.Add(new
                {
                    assetId = emote.id,
                    assetName = emote.name,
                    position = position
                });
                position++;
            }

            return new { data = emotesData };
        }

        [HttpGet("game-start-info")]
        public async Task<dynamic> GameStartInfo([FromQuery] long universeId)
        {
            var uni = (await services.games.MultiGetUniverseInfo([universeId])).FirstOrDefault();
            if (uni == null)
                return NotFound(new { errors = new[] { new { code = 0, message = "Universe not found" } } });

            return new
            {
                gameAvatarType = uni.universeAvatarType,
                allowCustomAnimations = "True",
                universeAvatarCollisionType = "OuterBox",
                universeAvatarBodyType = "Standard",
                jointPositioningType = "ArtistIntent",
                message = "",
                universeAvatarMinScales = new
                {
                    height = 0.9,
                    width = 0.7,
                    head = 0.95,
                    depth = 0.0,
                    proportion = 0.0,
                    bodyType = 0.0,
                },
                universeAvatarMaxScales = new
                {
                    height = 1.05,
                    width = 1.0,
                    head = 1.0,
                    depth = 0.0,
                    proportion = 1.0,
                    bodyType = 1.0,
                },
                universeAvatarAssetOverrides = Array.Empty<object>(),
                moderationStatus = (object?)null,
            };
        }
    }
}