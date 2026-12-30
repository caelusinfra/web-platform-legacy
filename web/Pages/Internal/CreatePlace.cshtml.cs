using Microsoft.AspNetCore.Mvc.RazorPages;
using Aisaka.Dto.Users;
using Aisaka.Logging;
using Aisaka.Models.Assets;
using Aisaka.Models.Trades;
using Aisaka.Services;
using Aisaka.Services.App.FeatureFlags;
using Type = Aisaka.Models.Assets.Type;

using Aisaka.WebCore.Pages;

namespace Aisaka.Web.Pages.Internal;

public class CreatePlace : RobloxPageModel
{
    public string? errorMessage { get; set; }
    public string? successUrl { get; set; }
    
    public void OnGet()
    {
        
    }

    public enum PlaceCreationFailureReason
    {
        Ok = 1,
        AccountTooNew,
        TooManyPlaces,
        TooInactive,
        LatestPlaceCreatedTooRecently,
        NotEnoughVisitsForNewPlace,
    }

    private string GetRedisKeyForRejection(long userId)
    {
        return "app_rejected_recently_for_place:v1.2:" + userId;
    }

    private async Task<bool> WasRejectedRecently(long userId)
    {
        var result = await Aisaka.Services.Cache.distributed.StringGetAsync(GetRedisKeyForRejection(userId));
        if (result != null)
            return true;
        return false;
    }

    public async Task<bool> IsActiveEnoughForPlace(long userId)
    {
        var log = Writer.CreateWithId(LogGroup.AbuseDetection);
        log.Info("start IsActiveEnoughForPlace with userId={0}", userId);
        
        var latestPlay = await services.games.GetOldestPlay(userId);

        // make sure they're a spender!
        var economyTotals = await services.economy.GetTransactionTotals(userId, TimeSpan.FromDays(30));
        if (Math.Abs(economyTotals.purchaseTotal) < 10)
        {
            log.Info("user has spent less than 10 robux in the past month");
            return false;
        }

        var gamesPlayed = (await services.games.GetRecentGamePlays(userId, TimeSpan.FromDays(7))).ToList();
        long timePlayedMinutes = 0;
        foreach (var item in gamesPlayed)
        {
            var ended = item.endedAt ?? item.createdAt.Add(TimeSpan.FromMinutes(1));
            var minutesDiff = (long)Math.Truncate(Math.Min((ended - item.createdAt).TotalMinutes, 1));
            log.Info("user played {0} for {1}m", item.placeId, minutesDiff);
            timePlayedMinutes += minutesDiff;
        }
        log.Info("user play time is {0}m", timePlayedMinutes);

        // must have played at least 10 minutes combined in the last week
        if (timePlayedMinutes < 1)
        {
            log.Info("user has not played for at least 10 minutes");
            return false;
        }
        

        Writer.Info(LogGroup.AbuseDetection, "User passed IsActiveEnoughForPlace: {0}", userId);

        return true; // OK
    }
    
    public async Task<PlaceCreationFailureReason> CanCreatePlace(long userId)
    {
        var log = Writer.CreateWithId(LogGroup.AbuseDetection);
        log.Info("start CanCreatePlace with userId={0}",userId);
        var userInfo = await services.users.GetUserById(userId);
        if (userInfo.created > DateTime.UtcNow.Subtract(TimeSpan.FromDays(1)))
        {
            log.Info("account is too new");
            return PlaceCreationFailureReason.AccountTooNew;
        }

        var createdPlaces = (await services.assets.GetCreations(CreatorType.User, userId, Type.Place, 0, 100)).ToArray();
        if (createdPlaces.Length != 0)
        {
            if (createdPlaces.Length > 25)
            {
                log.Info("account has too many places {0}", createdPlaces.Length);
                return PlaceCreationFailureReason.TooManyPlaces;
            }
            
            var placeDetails = (await services.games.MultiGetPlaceDetails(createdPlaces
                    .Select(c => c.assetId)))
                .ToArray();
            
            if (placeDetails.Length != createdPlaces.Length)
            {
                // uhhh
                log.Info("placeDetails len and createdPlaces len do not match: {0} vs {1}", placeDetails.Length, createdPlaces.Length);
                if (placeDetails.Length == 0)
                    throw new Exception("Place details len is zero while createdPlaces len is not zero");
            }

            
            var isAnyPlaceCreatedLessThanADayAgo =
                placeDetails.FirstOrDefault(v => v.created > DateTime.UtcNow.Subtract(TimeSpan.FromDays(1))) != null;
            

            if (isAnyPlaceCreatedLessThanADayAgo)
            {
                log.Info("account place was created less than a day ago");
                return PlaceCreationFailureReason.LatestPlaceCreatedTooRecently;
            }

            long totalPlaceVisits = 0;
        }


        if (await WasRejectedRecently(userId))
        {
            log.Info("user was already rejected recently");
            return PlaceCreationFailureReason.TooInactive;
        }

        if (await IsActiveEnoughForPlace(userId))
        {
            log.Info("user is active enough for a place. return OK");
            return PlaceCreationFailureReason.Ok;
        }

        await Aisaka.Services.Cache.distributed.StringSetAsync(GetRedisKeyForRejection(userId), "{}", TimeSpan.FromHours(12));
        log.Info("set recent rejection to true, user is too inactive");
        return PlaceCreationFailureReason.TooInactive;
    }

    private string GetMessage(PlaceCreationFailureReason reason)
    {
        return reason switch
        {
            PlaceCreationFailureReason.AccountTooNew =>
                "Your account is too new. Try again when your account is at least 3 days old.",
            PlaceCreationFailureReason.TooManyPlaces => "Your account already has the maximum amount of places on it.",
            PlaceCreationFailureReason.TooInactive => "Your account is too inactive to create a place. Staff cannot comment on the exact reason, so please do not ask. Try playing around some more, joining groups, buying items, then try again in a few days.",
            PlaceCreationFailureReason.LatestPlaceCreatedTooRecently => "Latest place was created too recently. Try again in a day.",
            PlaceCreationFailureReason.NotEnoughVisitsForNewPlace => "You do not have enough visits to create a new place. Try again in a few days.",
            _ => "Unknown reason. Code = " + reason.ToString(),
        };
    }

    public async Task OnPost()
    {
        if (userSession == null)
        {
            errorMessage = "Not logged in.";
            return;
        }

        if (!FeatureFlags.IsEnabled(FeatureFlag.CreatePlaceSelfService))
        {
            errorMessage = "Place creation is disabled globally at this time. Try again later.";
            return;
        }

        await using var createGameLock =
            await Aisaka.Services.Cache.redLock.CreateLockAsync("CreatePlaceSelfServiceV1:UserId:" + userSession.userId,
                TimeSpan.FromSeconds(10));
        
        if (!createGameLock.IsAcquired)
        {
            Writer.Info(LogGroup.AbuseDetection, "CreatePlace OnPost could not acquire createGameLock");
            errorMessage = "Too many attempts. Try again in a few seconds.";
            return;
        }

        var createStatus = await CanCreatePlace(userSession.userId);
        if (createStatus != PlaceCreationFailureReason.Ok)
        {
            errorMessage = GetMessage(createStatus);
            return;
        }
        Writer.Info(LogGroup.AbuseDetection, "CreatePlace OnPost userId={0} can create a place, creating it", userSession.userId);
        // create one!
        var asset = await services.assets.CreatePlace(userSession.userId, CreatorType.User, userSession.userId);
        // create universe too
        await services.games.CreateUniverse(asset.placeId);
        // give url
        successUrl = $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/places/{asset.placeId}/update";
    }
}