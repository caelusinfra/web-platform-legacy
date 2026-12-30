using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Aisaka.Dto.Avatar;
using Aisaka.WebCore.Exceptions;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.WebsiteModels;

namespace Aisaka.Web.Controllers.Avatar
{
    [ApiController]
    [Route("/v1/outfits")]
    [Host("avatar.caelus.lol")]
    public class OutfitsControllerV1 : ControllerBase
    {
        private void FeatureCheck()
        {
            FeatureFlags.FeatureCheck(FeatureFlag.AvatarsEnabled);
        }

        [HttpPost("{outfitId:long}/wear")]
        public async Task WearOutfit(long outfitId)
        {
            FeatureCheck();
            var outfitDetails = await services.avatar.GetOutfitById(outfitId);
            await services.avatar.RedrawAvatar(safeUserSession.userId, outfitDetails.assetIds, outfitDetails.details);
        }

        /// <summary>
        /// Create an outfit
        /// </summary>
        /// <remarks>
        /// Unlike Roblox, this method ignores the body parameters - it just uses the outfit of the authenticated user.
        /// </remarks>
        [HttpPost("create")]
        public async Task CreateOutfit([Required, FromBody] CreateOutfitRequest request)
        {
            FeatureCheck();
            var assets = await services.avatar.GetWornAssets(safeUserSession.userId);
            var existingAvatar = await services.avatar.GetAvatar(safeUserSession.userId);
            await services.avatar.CreateOutfit(safeUserSession.userId, request.name, existingAvatar.thumbnailUrl,
                existingAvatar.headshotUrl, new OutfitExtendedDetails()
                {
                    details = new OutfitAvatar
                    {
                        headColorId = existingAvatar.headColorId,
                        torsoColorId = existingAvatar.torsoColorId,
                        leftArmColorId = existingAvatar.leftArmColorId,
                        rightArmColorId = existingAvatar.rightArmColorId,
                        leftLegColorId = existingAvatar.leftLegColorId,
                        rightLegColorId = existingAvatar.rightLegColorId,
                        height = existingAvatar.scales.height,
                        width = existingAvatar.scales.width,
                        head = existingAvatar.scales.head,
                        // depth is always derived from width
                        depth = existingAvatar.scales.width,
                        proportion = existingAvatar.scales.proportion,
                        bodyType = existingAvatar.scales.bodyType,
                        avatarType = existingAvatar.avatarType,
                        userId = safeUserSession.userId,
                    },
                    assetIds = assets,
                });
        }

        [HttpPost("{outfitId:long}/delete")]
        public async Task DeleteOutfit(long outfitId)
        {
            FeatureCheck();
            var info = await services.avatar.GetOutfitById(outfitId);
            if (info.details.userId != safeUserSession.userId)
                throw new ForbiddenException(0, "Forbidden");

            await services.avatar.DeleteOutfit(outfitId);
        }

        /// <summary>
        /// Update an outfit
        /// </summary>
        /// <remarks>
        /// Unlike Roblox, this method ignores the body parameters - it just uses the outfit of the authenticated user.
        /// </remarks>
        [HttpPatch("{outfitId:long}")]
        public async Task UpdateOutfit(long outfitId, [Required, FromBody] UpdateOutfitRequest request)
        {
            FeatureCheck();
            var outfitDetails = await services.avatar.GetOutfitById(outfitId);
            if (outfitDetails.details.userId != safeUserSession.userId)
                throw new ForbiddenException();
            var assets = await services.avatar.GetWornAssets(safeUserSession.userId);
            var existingAvatar = await services.avatar.GetAvatar(safeUserSession.userId);
            await services.avatar.UpdateOutfit(outfitId, request.name, existingAvatar.thumbnailUrl,
                existingAvatar.headshotUrl, new OutfitExtendedDetails()
                {
                    details = new OutfitAvatar()
                    {
                        headColorId = existingAvatar.headColorId,
                        torsoColorId = existingAvatar.torsoColorId,
                        leftArmColorId = existingAvatar.leftArmColorId,
                        rightArmColorId = existingAvatar.rightArmColorId,
                        leftLegColorId = existingAvatar.leftLegColorId,
                        rightLegColorId = existingAvatar.rightLegColorId,
                        height = existingAvatar.scales.height,
                        width = existingAvatar.scales.width,
                        head = existingAvatar.scales.head,
                        // depth is always derived from width
                        depth = existingAvatar.scales.width,
                        proportion = existingAvatar.scales.proportion,
                        bodyType = existingAvatar.scales.bodyType,
                        avatarType = existingAvatar.avatarType,
                        userId = safeUserSession.userId,
                    },
                    assetIds = assets,
                });
        }

        //[HttpGet("{outfitId:long}/details")]
        //public async Task<ActionResult<dynamic>> GetOutfitDetails(long outfitId)
        //{
        //    FeatureCheck();
        //
        //    OutfitExtendedDetails outfit;
        //    try
        //    {
        //        outfit = await services.avatar.GetOutfitById(outfitId);
        //    }
        //    catch (RecordNotFoundException)
        //    {
        //        return NotFound();
        //    }
        //
        //    var assetIds = outfit.assetIds?.ToList() ?? new List<long>();
        //    var assetInfos = (await services.assets.MultiGetInfoById(assetIds)).ToList();
        //    var versionTasks = assetInfos.Select(ai => Task.Run(async () =>
        //    {
        //        try
        //        {
        //            return (Aisaka.Dto.Assets.AssetVersionEntry?)await services.assets.GetLatestAssetVersion(ai.id);
        //        }
        //        catch
        //        {
        //            return null;
        //        }
        //    })).ToList();
        //
        //    Aisaka.Dto.Assets.AssetVersionEntry?[] versionResults = Array.Empty<Aisaka.Dto.Assets.AssetVersionEntry?>();
        //    if (versionTasks.Count > 0)
        //    {
        //        try
        //        {
        //            versionResults = await Task.WhenAll(versionTasks);
        //        }
        //        catch
        //        {
        //        }
        //    }
        //
        //    var assets = assetInfos.Select(ai =>
        //    {
        //        var ver = versionResults.FirstOrDefault(v => v != null && v.assetId == ai.id);
        //        var currentVersionId = ver?.assetVersionId ?? 0L;
        //        return new
        //        {
        //            id = ai.id,
        //            name = ai.name,
        //            assetType = new
        //            {
        //                id = (int)ai.assetType,
        //                name = ai.assetType,
        //            },
        //            currentVersionId = currentVersionId
        //        };
        //    }).ToList();
        //
        //    var d = outfit.details;
        //
        //    var avatarType = d.avatar_type == 2 ? AvatarType.R15.ToString() : AvatarType.R6.ToString();
        //
        //    return new
        //    {
        //        id = outfitId,
        //        universeId = 0,
        //        name = d.name,
        //        assets = assets,
        //        bodyColors = new
        //        {
        //            headColorId = d.headColorId,
        //            torsoColorId = d.torsoColorId,
        //            rightArmColorId = d.rightArmColorId,
        //            leftArmColorId = d.leftArmColorId,
        //            rightLegColorId = d.rightLegColorId,
        //            leftLegColorId = d.leftLegColorId
        //        },
        //        scale = new
        //        {
        //            height = d.scale_height,
        //            width = d.scale_width,
        //            head = d.scale_head,
        //            depth = d.scale_depth,
        //            proportion = d.scale_proportion,
        //            bodyType = d.scale_body_type
        //        },
        //        playerAvatarType = avatarType,
        //        outfitType = "Avatar",
        //        isEditable = true,
        //        moderationStatus = (object?)null
        //    };
        //}
    }
}