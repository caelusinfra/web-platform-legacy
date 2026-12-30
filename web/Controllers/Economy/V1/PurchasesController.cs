using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Users;
using Aisaka.Services;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services.Exceptions;
using BadRequestException = Aisaka.WebCore.Exceptions.BadRequestException;
using ServiceProvider = Aisaka.Services.ServiceProvider;

namespace Aisaka.Web.Controllers.Economy
{
    [ApiController]
    [Route("/v1/purchases")]
    [Host("economy.caelus.lol")]
    public class PurchasesControllerV1 : ControllerBase
    {
        private void FeatureCheck()
        {
            FeatureFlags.FeatureCheck(FeatureFlag.EconomyEnabled);
        }

        private async Task PurchaseResellableItem(long assetId, PurchaseRequest request)
        {
            if (request.userAssetId == null)
                throw new BadRequestException(0, "BadRequest"); // how are we here?
            var userAsset = await services.users.GetUserAssetById(request.userAssetId.Value);
            // Confirm that the assetId provided in the request matches the asset id stored in the db
            if (userAsset.assetId != assetId)
                throw new BadRequestException(0, "assetId does not match provided assetId");
            // Confirm the user is not trying to buy their own item
            if (userAsset.userId == safeUserSession.userId)
                throw new BadRequestException(0, "BadRequest");
            // Check item data
            var itemData = await services.assets.GetAssetCatalogInfo(assetId);
            // Confirm item is limited
            if (!itemData.itemRestrictions.Contains("Limited") && !itemData.itemRestrictions.Contains("LimitedUnique"))
                throw new Exception("Cannot purchase non-limited and non limited-unique item");
            // If item is still for sale, it cannot be re-sold/purchased yet
            if (itemData.isForSale)
                throw new Exception("Item is still for sale");
            // If the price of the item does not match the price the requester expected, inform them the price changed
            if (userAsset.price == 0 || userAsset.price != request.expectedPrice)
                throw new Exception("Price has changed");
            // If the seller has changed, inform them the seller changed.
            // I'm not really sure how useful this is, but it's what Roblox does, so I'll leave it
            if (userAsset.userId != request.expectedSellerId)
                throw new Exception("Seller has changed");
            // Check if buyer has enough currency
            // Accuracy is not too important since this is re-checked anyway
            var buyerCurrency = await services.economy.GetUserRobux(safeUserSession.userId);
            // If user does not have enough money, they can't buy the item!
            if (buyerCurrency < userAsset.price)
                throw new BadRequestException(0, "BadRequest");
            // All validation logic seems to be complete. Let's do the actual transaction.
            await services.users.PurchaseResellableItem(safeUserSession.userId, userAsset.userAssetId);
        }

        private async Task PurchaseNormalItem(long assetId, PurchaseRequest request)
        {
            // Note: A lot of validation is duplicated in both this function and the transaction function. This is done because transactions and extra locks are slow - if someone starts spamming purchases where they don't have enough Robux, they could DOS transaction handling. If we do a ton of IF checks before starting the PG transaction, it's far less likely they'd take down our database (or cause unnecessary locks, breaking purchases for real customers, etc...)

            // First, confirm user does not own item already (When purchase normal is used, user can only own one copy of the assetId at any given time)
            var ownedCopies = (await services.users.GetUserAssets(safeUserSession.userId, assetId)).ToList();
            if (ownedCopies.Count != 0)
                throw new BadRequestException(0, "Asset is already owned");
            if (await services.users.HasUserPurchasedAssetBefore(safeUserSession.userId, assetId))
                throw new BadRequestException(0, "Asset has already been purchased");
            // Get the item data
            var details = await services.assets.GetAssetCatalogInfo(assetId);
            // Confirm it is for sale
            if (!details.isForSale)
                throw new BadRequestException(0, "Item is no longer for sale");
            // Confirm item is still for sale, if it has an offsale deadline
            var deadline = details.offsaleDeadline;
            if (deadline != null)
            {
                var isAfterDeadline = DateTime.UtcNow >= deadline;
                if (isAfterDeadline)
                {
                    // Mark item as no longer for sale, then error
                    await services.assets.UpdateItemIsForSale(details.id, false);
                    throw new BadRequestException(0, "Item is no longer for sale");
                }
            }
            // Confirm price matches
            var userBalance = await services.economy.GetUserBalance(safeUserSession.userId);
            if (details.price != request.expectedPrice)
                throw new BadRequestException(0, "Price has changed");
            // Confirm user has enough robux
            if (details.price > userBalance.robux)
                throw new BadRequestException(0, "Not enough robux");
            // Confirm seller matches
            if (details.creatorTargetId != request.expectedSellerId)
                throw new BadRequestException(0, "Seller has changed");

            // If has a specific sale count...
            if (details.serialCount != null && details.serialCount != 0)
            {
                var soldCopies = await services.users.CountSoldCopiesForAsset(details.id);
                var maxCopiesToSell = (int)details.serialCount;
                // If we have sold more than available, mark as not for sale then error
                if (soldCopies >= maxCopiesToSell)
                {
                    await services.assets.UpdateItemIsForSale(details.id, false);
                    throw new BadRequestException(0, "Item is no longer for sale");
                }
            }

            // Everything seems ok now, so purchase the item
            await services.users.PurchaseNormalItem(safeUserSession.userId, assetId, request.expectedCurrency);
        }

        /// <summary>
        /// Purchase an asset.
        /// </summary>
        /// <remarks>
        /// Note that we use assetId instead of productId in url, however, all our endpoints return an assetId instead of a productId for the productId param, so you are unlikely to need to code workarounds unless you hard-coded any productIds from Aisaka.
        /// </remarks>
        [HttpPost("products/{assetId:long}")]
        public async Task<dynamic> PurchaseAsset(long assetId, PurchaseRequest request)
        {
            FeatureCheck();
            if (!await PassesDiscordLinkGate(safeUserSession.userId))
                throw new RobloxException(403, 0, "Please link your Discord account to purchase items.");
            var stopwatch = new Stopwatch();
            stopwatch.Start();
            // some sanity checks
            if (request.expectedSellerId == safeUserSession.userId)
                throw new RobloxException(400, 0, "Bad userId");
            if (request.userAssetId is 0 or < 0)
                request.userAssetId = null;
            // Confirm asset is buyable

            if (request.userAssetId != null)
            {
                // User is making UAID purchase
                await PurchaseResellableItem(assetId, request);
                // Update sellers avatar in background (in case they were wearing the item they sold)
                Task.Run(async () =>
                {
                    using var avatarService = ServiceProvider.GetOrCreate<AvatarService>();
                    await avatarService.RedrawAvatar(request.expectedSellerId);
                });
            }
            else
            {
                // User is making normal purchase
                await PurchaseNormalItem(assetId, request);
            }

            stopwatch.Stop();
            // Report time
            Aisaka.Metrics.EconomyMetrics.ReportItemPurchaseTime(stopwatch.ElapsedMilliseconds,
                request.userAssetId != null);

            return new
            {
                purchased = true,
                reason = "Success",
                productId = assetId,
                currency = 1,
                price = request.expectedPrice,
                assetId = assetId,
                assetName = "",
                assetIsWearable = true,
                sellerName = request.expectedSellerId.ToString(),
                transactionVerb = "bought",
                isMultiPrivateSale = false,
            };
        }
    }
}