using Aisaka.Logging;
using Aisaka.Services;
using Aisaka.WebCore.Controllers;
using ServiceProvider = Aisaka.Services.ServiceProvider;
using System.Diagnostics;

namespace Aisaka.Web.BackgroundServices;

public static class FixThumbnails
{
        public static void StartThumbnailFixLoop()
        {
            // this thing is annoying in debug
#if DEBUG
            return;
#endif
            Task.Run(async () =>
            {
                while (true)
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(10));
                        await ThumbnailFixTask();
                    }
                    catch (Exception e)
                    {
                        Writer.Info(LogGroup.FixBrokenThumbnails, "Failure in Fix: {0}\n{1}", e.Message, e.StackTrace);
                    }
                    await Task.Delay(TimeSpan.FromMinutes(5));
                }
            });
        }

        private static async Task ThumbnailFixTask()
        {
            // Debug envs always have one site running, so we don't need a lock
#if !DEBUG
            await using var distributedThumbFixLock =
                await Aisaka.Services.Cache.redLock.CreateLockAsync("FixThumbnailsV1", TimeSpan.FromMinutes(10));
            if (!distributedThumbFixLock.IsAcquired)
            {
                Writer.Info(LogGroup.FixBrokenThumbnails, "could not acquire lock for thumb fix");
                return;
            }
            Writer.Info(LogGroup.FixBrokenThumbnails, "Acquired lock for fixing thumbnails");
    
            try
            {
                await FixAssetThumbnails();
            }
            catch (Exception e)
            {
                Writer.Info(LogGroup.FixBrokenThumbnails, "Error running FixAssetThumbnails(). will move to users. err={0}\n{1}", e.Message, e.StackTrace);
            }
    
            Writer.Info(LogGroup.FixBrokenThumbnails,"Fix thumbs for users");
            await FixUserThumbnails();
            Writer.Info(LogGroup.FixBrokenThumbnails, "fixed all thumbs");
#endif
        }

        private static async Task FixUserThumbnails()
        {
            using var thumbs = ServiceProvider.GetOrCreate<ThumbnailsService>();
            using var avatar = ServiceProvider.GetOrCreate<AvatarService>();

            var brokenIdsPassOne = (await thumbs.GetUserIdsWithBrokenThumbnails()).ToList();
            Writer.Info(LogGroup.FixBrokenThumbnails, "Got users with broken thumbs. Broken = {0}", brokenIdsPassOne.Count);
            foreach (var user in brokenIdsPassOne)
            {
                await Task.Delay(TimeSpan.FromSeconds(5)); // pace ourselves since repairing thumbs isn't as important as rendering new ones
                var t = new Stopwatch();
                t.Start();
                await using var isLocked = await Aisaka.Services.Cache.redLock.CreateLockAsync(avatar.GetAvatarRedLockKey(user),
                    TimeSpan.FromMinutes(5));
                t.Stop();
                // No acquire means the avatar is still being rendered
                if (!isLocked.IsAcquired)
                    continue;
                t.Stop();
                Writer.Info(LogGroup.FixBrokenThumbnails, "acquired lock for {0} in {1}ms", user, t.ElapsedMilliseconds);
                // Confirm avatar is still broken
                var av = await avatar.GetAvatar(user);
                if (av.headshotUrl != null && av.thumbnailUrl != null) continue;
                Writer.Info(LogGroup.FixBrokenThumbnails, "fix thumbnail for user {0}", user);
                // IgnoreLock because we are already calling function with a lock
                try
                {
                    await avatar.RedrawAvatar(user, null, null, null, true, true);
                }
                catch (Exception e)
                {
                    Writer.Info(LogGroup.FixBrokenThumbnails, "Error fixing user: {0}\n{1}", e.Message, e.StackTrace);
                }
            }
        }

        private static async Task FixAssetThumbnails()
        {
            var services = new ControllerServices();
            // Get all items updated over 5 minutes ago that do not have a thumb
            var itemsToFix = (await services.thumbnails.GetAssetIdsWithoutThumbnail()).ToList();
            Writer.Info(LogGroup.FixBrokenThumbnails, "Fixing {0} broken thumbnails", itemsToFix.Count);
            foreach (var item in itemsToFix)
            {
                await Task.Delay(TimeSpan.FromSeconds(5)); // pace ourselves since repairing thumbs isn't as important as rendering new ones
                using var cancellation = new CancellationTokenSource();
                cancellation.CancelAfter(TimeSpan.FromMinutes(2));
                Writer.Info(LogGroup.FixBrokenThumbnails, "Fixing asset {0}:{1}", item.assetId, item.assetType);
                try
                {
                    await services.assets.RenderAssetAsync(item.assetId, item.assetType, cancellation.Token);
                }
                catch (Exception e)
                {
                    Writer.Info(LogGroup.FixBrokenThumbnails, "Error fixing asset: {0}\n{1}", e.Message, e.StackTrace);
                }
            }
        }
    }