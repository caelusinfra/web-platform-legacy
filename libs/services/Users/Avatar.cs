using Dapper;
using InfluxDB.Client.Core;
using Aisaka.Dto;
using Aisaka.Dto.Assets;
using Aisaka.Dto.Avatar;
using Aisaka.Exceptions.Services.Users;
using Aisaka.Logging;
using Aisaka.Models.Assets;
using Aisaka.Models.Avatar;
using Aisaka.Rendering;
using Aisaka.Services.DbModels;
using Aisaka.Services.Exceptions;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Type = Aisaka.Models.Assets.Type;

namespace Aisaka.Services;

public class AvatarService : ServiceBase, IService
{
    public class AssetTypeGroups
    {
        public int[] clothing { get; set; }
        public int[] accessories { get; set; }
        public int[] avataranimations { get; set; }
        public int[] bodyparts { get; set; }
        public int[] packages { get; set; }
        public int[] all { get; set; }
    }
    
    public AssetTypeGroups recentAssetTypes = new AssetTypeGroups
    {
        clothing = new[]{2, 11, 12},
        accessories = new[]{8,41,42,43,44,45,46,47},
        avataranimations = new[]{48,50,51,52,53,54,55,61,18},
        bodyparts = new[]{17,27,28,29,30,31},
        packages = new[]{31},
        all = new[]{2, 11, 12, 8, 41, 42, 43, 44, 45, 46, 47, 48, 50, 51, 52, 53, 54, 55, 61, 18, 17, 27, 28, 29, 30, 31, 31, 19},
    };

    public async Task<IEnumerable<long>> GetWornAssets(long userId)
    {
        // useless inner join is intentional:
        // it's so that we filter out items the user no longer owns.
        return (await db.QueryAsync<Aisaka.Services.DbModels.AssetId>(
            "SELECT distinct(ua.asset_id) as assetId FROM user_avatar_asset av INNER JOIN user_asset ua ON ua.user_id = av.user_id AND ua.asset_id = av.asset_id WHERE av.user_id = :user_id", new
            {
                user_id = userId,
            })).Select(c => c.assetId);
    }

    public async Task<IEnumerable<long>> GetRecentItems(long userId)
    {
        var result =
            await db.QueryAsync(
                "SELECT distinct asset_id, max(id) FROM user_asset WHERE user_id = :user_id GROUP BY asset_id ORDER BY max(id) DESC, asset_id LIMIT 50",
                new
                {
                    user_id = userId,
                });
        return result.Select(c => (long) c.asset_id);
    }

    public async Task<IEnumerable<long>> GetRecentAvatarItems(long userId, int[] assetTypes)
    {
        var result =
            await db.QueryAsync(
                "SELECT asset_id FROM user_asset ua INNER JOIN asset a ON a.id = ua.asset_id WHERE user_id = :user_id AND a.asset_type = ANY(:types) ORDER BY ua.updated_at DESC LIMIT 25",
                new
                {
                    user_id = userId,
                    types = assetTypes.Select(i => (short)i).ToArray(),
                });
        return result.Select(c => (long) c.asset_id);
    }

    public async Task<AvatarWithColors> GetAvatar(long userId)
    {
        var existingAvatar = await db.QuerySingleOrDefaultAsync<DatabaseAvatarWithImages>(
            "SELECT * FROM user_avatar WHERE user_id = :user_id",
            new
            {
                user_id = userId,
            });
        if (existingAvatar == null)
            throw new RecordNotFoundException();
        return new AvatarWithColors()
        {
            headColorId = existingAvatar.head_color_id,
            torsoColorId = existingAvatar.torso_color_id,
            rightArmColorId = existingAvatar.right_arm_color_id,
            leftArmColorId = existingAvatar.left_arm_color_id,
            rightLegColorId = existingAvatar.right_leg_color_id,
            leftLegColorId = existingAvatar.left_leg_color_id,
            avatarType = existingAvatar.avatar_type,
            thumbnailUrl = existingAvatar.thumbnail_url,
            headshotUrl = existingAvatar.headshot_thumbnail_url,
            scales = new BodyScales
            {
                width = existingAvatar.scale_width,
                height = existingAvatar.scale_height,
                head = existingAvatar.scale_head,
                // depth is not user-controlled, it's always derived from width (Roblox parity)
                depth = existingAvatar.scale_width,
                proportion = existingAvatar.scale_proportion,
                bodyType = existingAvatar.scale_body_type
            }
        };
    }

    public async Task<ColorEntry> GetAvatarColors(long userId)
    {
        var existingAvatar = await db.QuerySingleOrDefaultAsync<DatabaseAvatar>(
            "SELECT head_color_id, torso_color_id, left_arm_color_id,right_arm_color_id,left_leg_color_id,right_leg_color_id FROM user_avatar WHERE user_id = :user_id",
            new
            {
                user_id = userId,
            });
        return new ColorEntry()
        {
            headColorId = existingAvatar.head_color_id,
            torsoColorId = existingAvatar.torso_color_id,
            rightArmColorId = existingAvatar.right_arm_color_id,
            leftArmColorId = existingAvatar.left_arm_color_id,
            rightLegColorId = existingAvatar.right_leg_color_id,
            leftLegColorId = existingAvatar.left_leg_color_id,
        };
    }

    public async Task<AvatarType> GetAvatarType(long userId)
    {
        var result = await db.QuerySingleOrDefaultAsync<AvatarType>(
            "SELECT avatar_type as avatarType FROM user_avatar WHERE user_id = :user_id",
            new
            {
                user_id = userId,
            });

        return result;
    }

    public async Task<BodyScales> GetAvatarScales(long userId)
    {
        var avatarScales = await db.QuerySingleOrDefaultAsync<BodyScales>(
            @"SELECT 
                scale_height as height,
                scale_width as width,
                scale_head as head,
                scale_depth as depth,
                scale_proportion as proportion,
                scale_body_type as bodyType
                FROM user_avatar WHERE user_id = :user_id",
            new
            {
                user_id = userId,
            });

        if (avatarScales != null)
        {
            // depth is not user-controlled, it's always derived from width (Roblox parity).
            // this also auto-heals rows that were persisted with a stale/zero depth value.
            avatarScales.depth = avatarScales.width;
        }

        return avatarScales;
    }

    private readonly Models.Assets.Type[] _wearableAssetTypes = new[]
    {
        Type.Shirt,
        Type.Pants,
        Type.TeeShirt,
        
        Type.Face,
        Type.Hat,
        Type.FrontAccessory,
        Type.BackAccessory,
        Type.WaistAccessory,
        Type.HairAccessory,
        Type.NeckAccessory,
        Type.ShoulderAccessory,
        Type.FaceAccessory,
        
        Type.LeftArm,
        Type.RightArm,
        Type.LeftLeg,
        Type.RightLeg,
        Type.Torso,
        Type.Head,
        
        Type.Gear,
        Type.RunAnimation,
        Type.WalkAnimation,
        Type.JumpAnimation,
        Type.ClimbAnimation,
        Type.SwimAnimation,
        Type.FallAnimation,
        Type.PoseAnimation,
        Type.IdleAnimation,
        Type.EmoteAnimation,

    };
    
    /// <summary>
    /// Filter the dirtyAssetIds. This will remove moderated/pending items, items the user doesn't own, invalid items, etc.
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="dirtyAssetIds"></param>
    /// <returns></returns>
    public async Task<IEnumerable<long>> FilterAssetsForRender(long userId, IEnumerable<long> dirtyAssetIds)
    {
        var assetIds = dirtyAssetIds.ToList();
        if (assetIds.Count != 0)
        {
            using var assets = ServiceProvider.GetOrCreate<AssetsService>();
            // Get the moderation status for each item
            var moderationStatus = (await db.QueryAsync<AssetModerationEntry>(
                "SELECT moderation_status as moderationStatus, id as assetId, asset_type as assetType FROM asset WHERE id = ANY(:ids)", new
                {
                    ids = assetIds,
                })).ToList();
            // Duplicate the list so we can mutate it
            var safeModList = moderationStatus.ToList();
            // Add package contents, if required. Batch all package lookups + their moderation
            // status into two queries total (avoids a per-package N+1).
            var packageItemIds = moderationStatus.Where(i => i.assetType == Type.Package).Select(i => i.assetId);
            var packageAssetMap = await assets.MultiGetPackageAssets(packageItemIds);
            var nestedAssetIds = packageAssetMap.Values.SelectMany(v => v).Distinct().ToList();
            if (nestedAssetIds.Count != 0)
            {
                var otherModStatus = (await db.QueryAsync<AssetModerationEntry>(
                    "SELECT moderation_status as moderationStatus, id as assetId, asset_type as assetType FROM asset WHERE id = ANY(:ids)", new
                    {
                        ids = nestedAssetIds,
                    })).ToList();
                foreach (var nestedAsset in otherModStatus)
                {
                    safeModList.Add(nestedAsset);
                    assetIds.Add(nestedAsset.assetId);
                }
            }
            var modByAssetId = new Dictionary<long, AssetModerationEntry>();
            foreach (var entry in safeModList)
                modByAssetId.TryAdd(entry.assetId, entry);
            // Filter items by moderation status - we only want to render ReviewApproved
            assetIds = assetIds.Where(c =>
            {
                if (!modByAssetId.TryGetValue(c, out var hasEntry)) return false;
                if (!_wearableAssetTypes.Contains(hasEntry.assetType)) return false;
                if (hasEntry.moderationStatus != ModerationStatus.ReviewApproved) return false;
                return true;
            }).ToList();
            // Finally, confirm user actually owns each assetId. Single query instead of one per asset.
            var ownedAssetIds = (await db.QueryAsync<long>(
                "SELECT DISTINCT asset_id FROM user_asset WHERE user_id = :user_id AND asset_id = ANY(:ids)",
                new
                {
                    user_id = userId,
                    ids = assetIds,
                })).ToHashSet();
            assetIds = assetIds.Where(id => ownedAssetIds.Contains(id)).ToList();
        }

        return assetIds;
    }

    public string GetAvatarHash(ColorEntry colors, IEnumerable<long> assetVersionIds, BodyScales scales, AvatarType rigType)
    {
        var assets = assetVersionIds.Distinct().ToList();
        assets.Sort((a, b) => a > b ? 1 : a == b ? 0 : -1);
        var str =
            $@"avatar-hash-1.5:
                {string.Join(",", assets)}:
                {colors.headColorId},
                {colors.torsoColorId},
                {colors.leftArmColorId},
                {colors.rightArmColorId},
                {colors.leftLegColorId},
                {colors.rightLegColorId},
                {scales.height},
                {scales.width},
                {scales.depth},
                {scales.proportion},
                {scales.head},
                {scales.bodyType},
                {(int)rigType},
            ";
        var hasher = SHA256.Create();
        var bits = hasher.ComputeHash(Encoding.UTF8.GetBytes(str));
        return Convert.ToHexString(bits).ToLower();
    }

    private async Task<IEnumerable<long>> MultiGetAssetVersionsFromAssetIds(IEnumerable<long> assetIds)
    {
        var ids = assetIds.Distinct().ToList();
        if (ids.Count == 0)
            return new List<long>();
        // Latest (highest id) asset_version per asset, in a single query via DISTINCT ON.
        // Note: assets with no asset_version rows are skipped here, whereas the old per-asset
        // path threw RecordNotFoundException. The result only feeds the avatar hash, which
        // sorts ids before hashing, so ordering does not matter.
        var rows = await db.QueryAsync(
            "SELECT DISTINCT ON (asset_id) id AS asset_version_id FROM asset_version WHERE asset_id = ANY(:ids) ORDER BY asset_id, id DESC",
            new { ids });
        return rows.Select(r => (long) r.asset_version_id).ToList();
    }

    /// <summary>
    /// Update the userId's avatar. Returns a hash. This does not render or validate anything.
    /// </summary>
    public async Task<string> UpdateUserAvatar(long userId, ColorEntry colors, IEnumerable<long> assetIds,
        BodyScales scales, AvatarType rigType)
    {
        var idsList = assetIds.ToList();
        return await InTransaction(async (trx) =>
        {
            await UpdateAsync("user_avatar", "user_id", userId, new
            {
                head_color_id = colors.headColorId,
                torso_color_id = colors.torsoColorId,
                right_arm_color_id = colors.rightArmColorId,
                left_arm_color_id = colors.leftArmColorId,
                right_leg_color_id = colors.rightLegColorId,
                left_leg_color_id = colors.leftLegColorId,
                scale_height = scales.height,
                scale_width = scales.width,
                scale_head = scales.head,
                scale_depth = scales.depth,
                scale_proportion = scales.proportion,
                scale_body_type = scales.bodyType,
                avatar_type = (int)rigType,
            });
            await db.ExecuteAsync("DELETE FROM user_avatar_asset WHERE user_id = :user_id", new
            {
                user_id = userId,
            });
            if (idsList.Count != 0)
            {
                // Single multi-row insert via unnest instead of one INSERT per asset.
                await db.ExecuteAsync(
                    "INSERT INTO user_avatar_asset (user_id, asset_id) SELECT :user_id, unnest(:asset_ids)",
                    new
                    {
                        user_id = userId,
                        asset_ids = idsList,
                    });
            }

            var assetVersions = await MultiGetAssetVersionsFromAssetIds(idsList);
            return GetAvatarHash(colors, assetVersions, scales, rigType);
        });
    }

    public async Task UpdateRigType(AvatarType type, long userId)
    {
        await db.ExecuteAsync(
            "UPDATE user_avatar SET avatar_type = :avatar_type WHERE user_id = :user_id",
            new
            {
                avatar_type = (int)type,
                user_id = userId,
            });
    }

    // DOES NOT CHECK FOR CORRECT SCALES, do it yourself below lal
    public async Task UpdateBodyScales(BodyScales scales, long userId)
    {
        // depth is not user-controlled. Force it to match width on every write so the
        // avatar never gets "stretched from the top" (Roblox parity - the editor only
        // exposes a single Width slider that controls both width and depth).
        scales.depth = scales.width;

        await db.ExecuteAsync(
            @"UPDATE user_avatar SET 
                       scale_height = :height,
                       scale_width = :width,
                       scale_head = :head,
                       scale_depth = :depth,
                       scale_proportion = :proportion,
                       scale_body_type = :bodyType
                  WHERE user_id = :userId",
            new
            {
                userId,
                height = Math.Round(scales.height, 2),
                width = Math.Round(scales.width, 2),
                head = Math.Round(scales.head, 2),
                depth = Math.Round(scales.width, 2),
                proportion = Math.Round(scales.proportion, 2),
                bodyType = Math.Round(scales.bodyType, 2),
            });
    }

    // LIMITS:
    /*
     * HEIGHT: 90-105%
     * WIDTH: 70-100%
     * HEAD: 90-100%
     * DEPTH: derived from width (no client input), so not validated here
     * PROPORTION: 0-100%
     * BODYTYPE: 0-100%
     */
    public bool AreScalesValid(BodyScales scales)
    {

        // i feel like there's a better way to do this but idk lal
        if (scales.height > 1.05 || scales.height < 0.9) return false;
        if (scales.width > 1 || scales.width < 0.7) return false;
        if (scales.head > 1 || scales.head < 0.9) return false;
        // depth is calculated from width on write/read, so any client-supplied depth is ignored
        if (scales.proportion > 1 || scales.proportion < 0) return false;
        if (scales.bodyType > 1 || scales.bodyType < 0) return false;

        return true;
    }

    public async Task UpdateUserAvatarImages(long userId, string? headshotImage, string? thumbnailImage)
    {
        await db.ExecuteAsync(
            "UPDATE user_avatar SET thumbnail_url = :thumbnail_url, headshot_thumbnail_url = :headshot_url WHERE user_id = :user_id",
            new
            {
                user_id = userId,
                thumbnail_url = thumbnailImage,
                headshot_url = headshotImage,
            });
    }

    public async Task UpdateUserAvatarHeadshotImage(long userId, string? headshotImage)
    {
        await db.ExecuteAsync(
            "UPDATE user_avatar SET headshot_thumbnail_url = :headshot_url WHERE user_id = :user_id",
            new
            {
                user_id = userId,
                headshot_url = headshotImage,
            });
    }

    public async Task<IEnumerable<OutfitEntry>> GetUserOutfits(long userId, int limit, int offset)
    {
        return await db.QueryAsync<OutfitEntry>(
            "SELECT id, name, created_at as created FROM user_outfit WHERE user_id = :user_id ORDER BY id DESC LIMIT :limit OFFSET :offset",
            new
            {
                user_id = userId,
                limit = limit,
                offset = offset,
            });
    }

    public async Task<OutfitExtendedDetails> GetOutfitById(long outfitId)
    {
        var result = await db.QuerySingleOrDefaultAsync<OutfitAvatar>(
            @"SELECT 
                name,
                avatar_type as avatar_type,
                scale_height as scale_height,
                scale_width as scale_width,
                scale_head as scale_head,
                scale_depth as scale_depth,
                scale_proportion as scale_proportion,
                scale_body_type as scale_body_type,
                head_color_id as headColorId,
                torso_color_id as torsoColorId,
                left_arm_color_id as leftArmColorId,
                right_arm_color_id as rightArmColorId,
                left_leg_color_id as leftLegColorId,
                right_leg_color_id as rightLegColorId,
                user_id as userId,
                created_at as created
            FROM user_outfit WHERE id = :id",
            new
            {
                id = outfitId,
            });

        if (result == null) throw new RecordNotFoundException();

        var assets =
            (await db.QueryAsync<Aisaka.Services.DbModels.AssetId>(
                "SELECT asset_id as assetId FROM user_outfit_asset WHERE outfit_id = :outfit_id",
                new {outfit_id = outfitId})).Select(c => c.assetId);

        return new OutfitExtendedDetails()
        {
            assetIds = assets,
            details = result,
        };
    }

    public async Task CreateOutfit(long userId, string name, string? thumbnailUrl, string? headshotUrl,
        OutfitExtendedDetails outfitDetails)
    {
        var existingOutfitCount = await db.QuerySingleOrDefaultAsync<Total>(
            "SELECT COUNT(*) as total FROM user_outfit WHERE user_id = :user_id", new
            {
                user_id = userId,
            });

        if (existingOutfitCount.total >= 100)
            throw new RobloxException(400, 0, "You have reached the maximum number of outfits.");
        if (string.IsNullOrEmpty(name) || string.IsNullOrWhiteSpace(name))
            throw new RobloxException(400, 0, "Outfit name is required.");
        if (name.Length > 25)
            throw new RobloxException(400, 0, "Outfit name is too long.");
        // image check
        if (string.IsNullOrWhiteSpace(thumbnailUrl) || string.IsNullOrWhiteSpace(headshotUrl))
            throw new RobloxException(400, 0, "Outfit thumbnail is not ready yet. Please try again.");

        await InTransaction(async (trx) =>
        {

            var id = await InsertAsync("user_outfit", new
            {
                name = name,
                user_id = userId,
                // colors
                head_color_id = outfitDetails.details.headColorId,
                torso_color_id = outfitDetails.details.torsoColorId,
                left_arm_color_id = outfitDetails.details.leftArmColorId,
                right_arm_color_id = outfitDetails.details.rightArmColorId,
                left_leg_color_id = outfitDetails.details.leftLegColorId,
                right_leg_color_id = outfitDetails.details.rightLegColorId,
                // type
                avatar_type = outfitDetails.details.avatarType,
                // images
                headshot_thumbnail_url = headshotUrl,
                thumbnail_url = thumbnailUrl,
            });
            var outfitAssetIds = outfitDetails.assetIds.ToList();
            if (outfitAssetIds.Count > 0)
            {
                await db.ExecuteAsync(
                    "INSERT INTO user_outfit_asset (outfit_id, asset_id) SELECT :outfit_id, unnest(:asset_ids)",
                    new { outfit_id = id, asset_ids = outfitAssetIds });
            }

            return 0;
        });
    }

    public async Task UpdateOutfit(long outfitId, string name, string? thumbnailUrl, string? headshotUrl,
        OutfitExtendedDetails outfitDetails)
    {

        // Use generic exception since I'm too lazy to implement pekora's - Brodie
        if (string.IsNullOrEmpty(name) || string.IsNullOrWhiteSpace(name))
            throw new Exception();
        if (name.Length > 25)
            throw new Exception();
        // image check
        if (string.IsNullOrWhiteSpace(thumbnailUrl) || string.IsNullOrWhiteSpace(headshotUrl))
            throw new Exception();
        await InTransaction(async (trx) =>
        {
            await UpdateAsync("user_outfit", outfitId, new
            {
                name = name,
                // colors
                head_color_id = outfitDetails.details.headColorId,
                torso_color_id = outfitDetails.details.torsoColorId,
                left_arm_color_id = outfitDetails.details.leftArmColorId,
                right_arm_color_id = outfitDetails.details.rightArmColorId,
                left_leg_color_id = outfitDetails.details.leftLegColorId,
                right_leg_color_id = outfitDetails.details.rightLegColorId,
                // type
                avatar_type = outfitDetails.details.avatarType,
                // images
                headshot_thumbnail_url = headshotUrl,
                thumbnail_url = thumbnailUrl,
            });
            await db.ExecuteAsync("DELETE FROM user_outfit_asset WHERE outfit_id = :id", new {id = outfitId});
            var outfitAssetIds = outfitDetails.assetIds.ToList();
            if (outfitAssetIds.Count > 0)
            {
                await db.ExecuteAsync(
                    "INSERT INTO user_outfit_asset (outfit_id, asset_id) SELECT :outfit_id, unnest(:asset_ids)",
                    new { outfit_id = outfitId, asset_ids = outfitAssetIds });
            }

            return 0;
        });
    }

    // I don't think we need this anymore but just commented incase

    //public async Task UpdateAvatarType (long userId)
    //{
    //    AvatarWithColors avatar = await GetAvatar(userId);
    //    await InTransaction(async (trx) =>
    //    {
    //        await UpdateAsync("user_avatar", "user_id", userId, new
    //        {
    //            avatar_type = avatar.avatar_type == 1 ? AvatarType.R15 : AvatarType.R6,
    //        });
    //
    //        return 0;
    //    });
    //}

    public async Task DeleteOutfit(long outfitId)
    {
        await InTransaction(async (t) =>
        {
            await db.ExecuteAsync("DELETE FROM user_outfit WHERE id = :id", new
            {
                id = outfitId,
            });
            await db.ExecuteAsync("DELETE FROM user_outfit_asset WHERE outfit_id = :outfit_id", new
            {
                outfit_id = outfitId,
            });
            return 0;
        });
    }

    private async Task<bool> ConfirmAssetSelectionIsOkForRender(IEnumerable<long> unknownAssetIds)
    {
        var assets = new AssetsService();
        var assetIds = unknownAssetIds.ToList();
        if (assetIds.Count == 0) return true;
        var details = await assets.MultiGetInfoById(assetIds);

        // vars
        var gear = 0;
        var face = 0;
        var shirt = 0;
        var pants = 0;
        var tShirt = 0;
        var accessories = 0;
        var leftArm = 0;
        var rightArm = 0;
        var leftLeg = 0;
        var rightLeg = 0;
        var torso = 0;
        var head = 0;
        var animations = 0;
        var emotes = 0;
        var climbAnimation = 0;
        var fallAnimation = 0;
        var idleAnimation = 0;
        var walkAnimation = 0;
        var runAnimation = 0;
        var jumpAnimation = 0;
        var poseAnimation = 0;
        var swimAnimation = 0;

        foreach (var item in details)
        {
            switch (item.assetType)
            {
                case Type.TeeShirt:
                    tShirt++;
                    break;
                case Type.Shirt:
                    shirt++;
                    break;
                case Type.Pants:
                    pants++;
                    break;
                case Type.Animation:
                    animations++;
                    break;
                case Type.Gear:
                    gear++;
                    break;
                case Type.Face:
                    face++;
                    break;
                case Type.Hat:
                case Type.FrontAccessory:
                case Type.BackAccessory:
                case Type.HairAccessory:
                case Type.NeckAccessory:
                case Type.ShoulderAccessory:
                case Type.WaistAccessory:
                case Type.FaceAccessory:
                    accessories++;
                    break;
                case Type.Head:
                    head++;
                    break;
                case Type.Torso:
                    torso++;
                    break;
                case Type.LeftArm:
                    leftArm++;
                    break;
                case Type.RightArm:
                    rightArm++;
                    break;
                case Type.LeftLeg:
                    leftLeg++;
                    break;
                case Type.RightLeg:
                    rightLeg++;
                    break;
                case Type.FallAnimation:
                    fallAnimation++;
                    break;
                case Type.ClimbAnimation:
                    climbAnimation++;
                    break;
                case Type.IdleAnimation:
                    idleAnimation++;
                    break;
                case Type.WalkAnimation:
                    walkAnimation++;
                    break;
                case Type.RunAnimation:
                    runAnimation++;
                    break;
                case Type.JumpAnimation:
                    jumpAnimation++;
                    break;
                case Type.PoseAnimation:
                    poseAnimation++;
                    break;
                case Type.EmoteAnimation:
                    emotes++;
                    break;
                case Type.SwimAnimation:
                    swimAnimation++;
                    break;
                default:
                    throw new Exception("Unexpected asset type: " + item.assetType);
            }
        }

        if (gear > 1) return false;
        if (tShirt > 1 || shirt > 1 || pants > 1) return false;
        if (face > 1) return false;
        // Orginal is 7
        if (accessories > 15) return false;
        if (leftArm > 1 || rightArm > 1 || leftLeg > 1 || rightLeg > 1 || torso > 1 || head > 1) return false;
        if (emotes > 8) return false;
        if (idleAnimation > 1 ||
            walkAnimation > 1 ||
            runAnimation > 1 ||
            jumpAnimation > 1 ||
            poseAnimation > 1 ||
            swimAnimation > 1 ||
            fallAnimation > 1)
        {
            return false;
        }

        return true;
    }
    private bool IsColorValid(int color)
    {
        var allColors = Aisaka.Models.Avatar.AvatarMetadata.GetColors();
        foreach (var item in allColors)
        {
            if (item.brickColorId == color)
            {
                return true;
            }
        }

        return false;
    }

    public bool AreColorsOk(ColorEntry colors)
    {
        if (!IsColorValid(colors.headColorId)) return false;
        if (!IsColorValid(colors.torsoColorId)) return false;
        if (!IsColorValid(colors.leftArmColorId)) return false;
        if (!IsColorValid(colors.rightArmColorId)) return false;
        if (!IsColorValid(colors.leftLegColorId)) return false;
        if (!IsColorValid(colors.rightLegColorId)) return false;
        return true;
    }

    public string GetAvatarRedLockKey(long userId)
    {
        return $"update avatar web v1 {userId}";
    }

    public async Task RedrawAvatar(long userId, IEnumerable<long>? newAssetIds = null, ColorEntry? colors = null,
        AvatarType? avatarType = null, bool forceRedraw = false, bool ignoreLock = false, 
        bool skipRender = false, BodyScales? scales = null)
    {
        // required services
        using var assets = ServiceProvider.GetOrCreate<AssetsService>();

        await using var redLock =
            await Cache.redLock.CreateLockAsync(GetAvatarRedLockKey(userId), TimeSpan.FromSeconds(5));
        if (!redLock.IsAcquired && !ignoreLock) throw new LockNotAcquiredException();

        var assetIds = newAssetIds?.ToList();

        // If list provided is null, then the caller wants us to grab the items ourselves

        avatarType ??= await GetAvatarType(userId); 
        scales ??= await GetAvatarScales(userId);
        colors ??= await GetAvatarColors(userId);
        assetIds ??= (await GetWornAssets(userId)).ToList();

        // TODO: do we check if avatar type is valid? probably not but either way that should prob be rewritten
        //  (the way we get AvatarType from int
        if (!AreColorsOk(colors))
            throw new RobloxException(400, 0, "Colors are invalid");
        if (!AreScalesValid(scales) && userId is not (68 or 3))
            throw new RobloxException(400, 0, "Scales are invalid");

        if (assetIds.Count != 0)
        {
            assetIds = (await FilterAssetsForRender(userId, assetIds)).ToList();
        }

        var assetsOk = await ConfirmAssetSelectionIsOkForRender(assetIds);
        if (!assetsOk)
            throw new RobloxException(400, 0, "One or more assets are invalid");
        // Now, update the avatar. This returns a hash
        var avatarHash = await UpdateUserAvatar(userId, colors, assetIds, scales, avatarType.Value);

        if (skipRender) return;
        // We don't wanna waste time rendering if we don't have to

        // Get our image urls
        var thumbnailUrl = $"{avatarHash}_thumbnail.png";
        var headshotUrl = $"{avatarHash}_headshot.png";
        if (!forceRedraw)
        {
            // Check if the hash exists already - If they do, we can skip rendering!
            if (await Storage.FileStorage.ExistsAsync(Storage.StorageArea.Thumbnail, $"{avatarHash}_thumbnail.png") &&
                await Storage.FileStorage.ExistsAsync(Storage.StorageArea.Thumbnail, $"{avatarHash}_headshot.png"))
            {
                // Since both files exist, we can just update the URL and exit
                await UpdateUserAvatarImages(userId, headshotUrl, thumbnailUrl);
                return;
            }
        }
        // We have to call render library now.

        await UpdateUserAvatarImages(userId, null, null);

        // Sane timeout of 2 minutes. If a render takes longer than this, something's probably broken
        using var cancellation = new CancellationTokenSource();
        cancellation.CancelAfter(TimeSpan.FromMinutes(2));
        // Make both requests at once
        var tasks = new List<Task<string>>()
        {
            RenderingHandler.RequestHeadshotThumbnail(userId),
            RenderingHandler.RequestPlayerThumbnail(userId),
        };
        var result = await Task.WhenAll(tasks);
        var headshotResult = result[0];
        var thumbnailResult = result[1];

        if (headshotResult == null || thumbnailResult == null)
        {
            Writer.Info(LogGroup.GeneralRender, "Render returned null for user {0} (headshot={1}, thumbnail={2}), skipping upload.", userId, headshotResult != null, thumbnailResult != null);
            return;
        }

        try
        {
            byte[] headshotBytes = await RenderingHandler.ResizeImage<byte[], string>(headshotResult, 300, 300);
            using (var headshotStream = new MemoryStream(headshotBytes))
                await Storage.FileStorage.PutAsync(Storage.StorageArea.Thumbnail, $"{avatarHash}_headshot.png", headshotStream);

            byte[] thumbnailBytes = await RenderingHandler.ResizeImage<byte[], string>(thumbnailResult, 1024, 1024);
            using (var thumbnailStream = new MemoryStream(thumbnailBytes))
                await Storage.FileStorage.PutAsync(Storage.StorageArea.Thumbnail, $"{avatarHash}_thumbnail.png", thumbnailStream);
        }
        catch (Exception ex)
        {
            Writer.Info(LogGroup.GeneralRender, "Failed to save headshot or thumbnail for user {0}: {1}", userId, ex.Message);
            return;
        }

        await UpdateUserAvatarImages(userId, headshotUrl, thumbnailUrl);
    }

    public bool IsThreadSafe()
    {
        return true;
    }

    public bool IsReusable()
    {
        return false;
    }
}