using Aisaka.Dto.Avatar;
using Aisaka.Services;

// not how i want this to be done

namespace Aisaka.Web.Controllers.Avatar
{
    internal static class AvatarResponse
    {
        internal static async Task<dynamic> Build(long userId, AvatarService avatarService, AssetsService assetsService)
        {
            var assets = await avatarService.GetWornAssets(userId);
            var multiGetResults = await assetsService.MultiGetInfoById(assets);
            var existingAvatar = await avatarService.GetAvatar(userId);
            // If we dont have an avatar then its most likely a game loading a avatar
            // try
            // {
            //     existingAvatar = await services.avatar.GetAvatar(userId);
            // }
            // catch (RecordNotFoundException)
            // {
            //     return Redirect("https://avatar.roblox.com/v1/avatar-fetch?userId=" + userId);
            // }

            return new
            {
                scales = new
                {
                    existingAvatar.scales.height,
                    existingAvatar.scales.width,
                    existingAvatar.scales.head,
                    depth = existingAvatar.scales.width,
                    existingAvatar.scales.proportion,
                    existingAvatar.scales.bodyType,
                },
                playerAvatarType = existingAvatar.avatarType.ToString(),
                bodyColors = (ColorEntry)existingAvatar,
                assets = multiGetResults.Select(c => new
                {
                    id = c.id,
                    name = c.name,
                    assetType = new
                    {
                        id = (int)c.assetType,
                        name = c.assetType,
                    },
                    currentVersionId = c.id,
                }),
            };
        }
    }
}
