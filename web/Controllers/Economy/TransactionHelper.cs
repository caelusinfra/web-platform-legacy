using Aisaka.Models;
using Aisaka.Models.Assets;
using Aisaka.Services;
using Aisaka.Models.Economy;
using Aisaka.WebCore.Exceptions;

namespace Aisaka.Web.Controllers.Economy
{
    internal static class TransactionHelper
    {
        internal static async Task<RobloxCollectionPaginated<dynamic>> GetTransactions(
            long creatorId, CreatorType creatorType, string transactionType, int limit,
            EconomyService economyService, string? cursor = null)
        {
            var offset = cursor != null ? int.Parse(cursor) : 0;
            if (limit is > 100 or < 1) limit = 10;
            PurchaseType? typeId = transactionType?.ToLower() switch
            {
                "sale" => PurchaseType.Sale,
                "purchase" => PurchaseType.Purchase,
                "premiumStipend" => PurchaseType.BuildersClubStipend,
                "group-payout" => PurchaseType.GroupPayouts,
                "grouppayout" => PurchaseType.GroupPayouts,
                "grouppayouts" => PurchaseType.GroupPayouts,
                "group-payouts" => PurchaseType.GroupPayouts,
                _ => null
            };
            if (typeId == null || !Enum.IsDefined(typeof(PurchaseType), typeId.Value))
                throw new BadRequestException();
            var transactions = (await economyService.GetTransactions(creatorId, creatorType, typeId.Value, limit, offset)).ToList();
            return new()
            {
                nextPageCursor = transactions.Count >= limit ? (limit + offset).ToString() : null,
                previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                data = transactions.Select(c =>
                {
                    dynamic details;
                    string? typeOverride = null;
                    if (c.subType is TransactionSubType.ItemPurchase or TransactionSubType.ItemResale
                        or TransactionSubType.ItemResalePurchase or TransactionSubType.ItemSale)
                    {
                        details = new
                        {
                            id = c.assetId,
                            userAssetId = c.userAssetId,
                            name = c.assetName,
                            type = "Asset",
                        };
                    }
                    else if (c.subType is TransactionSubType.UsernameChange)
                    {
                        details = new
                        {
                            name = "Username Change",
                            type = "RobloxProduct",
                        };
                    }
                    else if (c.subType is TransactionSubType.PositionOpen)
                    {
                        details = new
                        {
                            name = "Position Open",
                            type = "RobloxProduct",
                        };
                    }
                    else if (c.subType is TransactionSubType.PositionClose)
                    {
                        details = new
                        {
                            name = "Position Close",
                            type = "RobloxProduct",
                        };
                    }
                    else if (c.subType is TransactionSubType.PositionSale)
                    {
                        details = new
                        {
                            name = "Position",
                            type = "RobloxProduct",
                        };
                    }
                    else if (c.subType is TransactionSubType.PositionPurchase)
                    {
                        details = new
                        {
                            name = "Position",
                            type = "RobloxProduct",
                        };
                    }
                    else if (c.subType is TransactionSubType.GroupRoleSet)
                    {
                        details = new
                        {
                            name = "GroupRoleSet",
                            type = "RobloxProduct",
                        };
                    }
                    else if (c.subType is TransactionSubType.GroupCreation)
                    {
                        details = new
                        {
                            name = "Group",
                            type = "RobloxProduct",
                        };
                    }
                    else if (c.subType is TransactionSubType.AudioUploadLong)
                    {
                        details = new
                        {
                            name = "Audio: Long Music",
                            type = "RobloxProduct",
                        };
                    }
                    else if (c.subType is TransactionSubType.GroupPayoutReceived)
                    {
                        details = null;
                        typeOverride = "Group Revenue Payout";
                    }
                    else
                    {
                        // TODO: Don't error, but log this somewhere so we know to add the missing subType
                        throw new Exception("Unexpected subType: " + c.subType);
                    }
                    return new
                    {
                        c.id,
                        transactionType = typeOverride ?? c.type.ToString(),
                        created = c.createdAt,
                        isPending = false,
                        agent = new
                        {
                            // always fallback to user for legacy compat
                            id = c.groupIdTwo ?? c.userIdTwo,
                            type = c.groupIdTwo != null ? CreatorType.Group : CreatorType.User,
                            name = c.groupName ?? c.username,
                        },
                        details,
                        currency = new
                        {
                            amount = c.amount,
                            type = c.currency.ToString(),
                        }
                    };
                })
            };
        }
    }
}