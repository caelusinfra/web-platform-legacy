using Microsoft.AspNetCore.Mvc;
using Aisaka.Models.Assets;
using Aisaka.WebCore.Attributes;
using Newtonsoft.Json;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/")]
    [Host("www.caelus.lol")]
    public class UsersController : ControllerBase
    {
        [HttpGet("users/{userId:long}")]
        public async Task<IActionResult> userInfo(long userId)
        {

            var userInfo = await services.users.GetUserById(userId);
            var data = new
            {
                Id = userId,
                Username = userInfo.username,
            };

            return Content(JsonConvert.SerializeObject(data), "application/json");
        }

        [HttpGet("users/favorites/list-json")]
        public async Task<dynamic> GetFavoritesLegacy(long userId, Models.Assets.Type assetTypeId, int pageNumber = 1,
            int itemsPerPage = 10)
        {
            if (pageNumber < 1) pageNumber = 1;
            if (itemsPerPage < 1 || itemsPerPage > 100) itemsPerPage = 10;

            // /users/favorites/list-json?assetTypeId=9&itemsPerPage=100&pageNumber=1&userId=3081467602
            var favs = await services.assets.GetFavoritesOfType(userId, assetTypeId, itemsPerPage,
                (itemsPerPage * pageNumber) - itemsPerPage);
            var details = (await services.assets.MultiGetInfoById(favs.Select(c => c.assetId))).ToList();
            var universeStuff =
                await services.games.MultiGetPlaceDetails(details.Where(c => c.assetType == Models.Assets.Type.Place)
                    .Select(c => c.id));

            return new
            {
                IsValid = true,
                Data = new
                {
                    Page = pageNumber,
                    ItemsPerPage = itemsPerPage,
                    PageType = "favorites",
                    Items = details.Select(c =>
                    {
                        var details = universeStuff.FirstOrDefault(x => x.placeId == c.id);

                        return new
                        {
                            AssetRestrictionIcon = new
                            {
                                CssTag = c.itemRestrictions.Contains("LimitedUnique") ? "limited-unique" :
                                    c.itemRestrictions.Contains("Limited") ? "limited" : "",
                            },
                            Item = new
                            {
                                AssetId = c.id,
                                UniverseId = details?.universeId,
                                Name = c.name,
                                AbsoluteUrl = "/catalog/" + c.id + "/--",
                                AssetType = (int) c.assetType,
                                AssetCategory = 0,
                                CurrentVersionId = 0,
                                LastUpdated = (string?) null,
                            },
                            Creator = new
                            {
                                Id = c.creatorTargetId,
                                Name = c.creatorName,
                                Type = (int) c.creatorType,
                                CreatorProfileLink = c.creatorType == CreatorType.Group
                                    ? "/groups?gid=" + c.creatorTargetId
                                    : "/users/" + c.creatorTargetId + "/profile",
                            },
                            Product = new
                            {
                                PriceInRobux = c.price,
                                IsForSale = c.isForSale,
                                IsLimited = c.itemRestrictions.Contains("Limited"),
                                IsLimitedUnique = c.itemRestrictions.Contains("LimitedUnique"),
                                IsFree = c.price == 0,
                            },
                        };
                    }),
                },
            };
        }

        [HttpGet("users/inventory/list-json")]

        public async Task<dynamic> GetUserInventoryLegacy(long userId, Models.Assets.Type assetTypeId, string? cursor = "",
            int itemsPerPage = 10)
        {
            var count = await services.inventory.CountInventory(userId, assetTypeId);
            if (count == 0)
                return new
                {
                    IsValid = true,
                    Data = new
                    {
                        TotalItems = 0,
                        nextPageCursor = (string?)null,
                        previousPageCursor = (string?)null,
                        PageType = "inventory",
                        Items = Array.Empty<int>(),
                    }
                };
            int offset = !string.IsNullOrWhiteSpace(cursor) ? int.Parse(cursor) : 0;
            int limit = itemsPerPage;
            if (limit is > 100 or < 1) limit = 10;

            var isStaff = await StaffFilterAttribute.IsStaff(safeUserSession.userId);
            var canView = await services.inventory.CanViewInventory(userId, userSession?.userId ?? 0);

            if (!isStaff && !canView)
            {
                return new
                {
                    IsValid = false,
                    Data = "User does not exist",
                };
            }

            var result = (await services.inventory.GetInventory(userId, assetTypeId, "desc", limit, offset)).ToList();
            var moreAvailable = count > (offset + limit);

            return new
            {
                IsValid = true,
                Data = new
                {
                    TotalItems = count,
                    Start = 0,
                    End = -1,
                    Page = ((int) (offset / limit))+1,
                    nextPageCursor = moreAvailable ? (offset + limit).ToString() : null,
                    previousPageCursor = offset >= limit ? (offset - limit).ToString() : null,
                    ItemsPerPage = limit,
                    PageType = "inventory",
                    Items = result.Select(c =>
                    {
                        return new
                        {
                            AssetRestrictionIcon = new
                            {
                                CssTag = c.isLimitedUnique ? "limited-unique" : c.isLimited ? "limited" : "",
                            },
                            Item = new
                            {
                                AssetId = c.assetId,
                                UniverseId = (long?) null,
                                Name = c.name,
                                AbsoluteUrl = "/item-item?id=" + c.assetId,
                                AssetType = (int) c.assetTypeId,
                            },
                            Creator = new
                            {
                                Id = c.creatorId,
                                Name = c.creatorName,
                                Type = (int) c.creatorType,
                                CreatorProfileLink = c.creatorType == CreatorType.User
                                    ? $"/users/{c.creatorId}/profile"
                                    : $"/groups?gid={c.creatorId}",
                            },
                            Product = new
                            {
                                PriceInRobux = c.originalPrice ?? 0,
                                SerialNumber = c.serialNumber,
                            },
                            PrivateSeller = (object?) null,
                            Thumbnail = new { },
                            UserItem = new { },
                        };
                    }),
                },
            };
        }

        [HttpGet("users/profile/robloxcollections-json")]
        public async Task<dynamic> GetUserCollections(long userId)
        {
            var result = (await services.inventory.GetCollections(userId)).ToList();
            if (result.Count < 1)
            {
                var inventory = await services.inventory.GetInventory(userId, Models.Assets.Type.Hat, "desc", 6, 0);
                result = inventory.Take(6).Select(c => c.assetId).ToList();
            }
            var items = (await services.assets.MultiGetInfoById(result)).ToArray();
            return new
            {
                CollectionsItems = result.Select(id =>
                {
                    var c = items.First(i => i.id == id);
                    return new
                    {
                        Id = c.id,
                        AssetSeoUrl = $"/item-item?id=" + c.id,
                        Name = c.name,
                        FormatName = (string?) null,
                        Thumbnail = new
                        {
                            Final = true,
                            Url = $"/thumbs/asset.ashx?assetId={c.id}&width=420&height=420&format=png",
                            Id = c.id,
                        },
                        AssetRestrictionIcon = new
                        {
                            TooltipText = (string?) null,
                            CssTag = c.itemRestrictions.Contains("Limited") ? "limited" :
                                c.itemRestrictions.Contains("LimitedUnique") ? "limited-unique" : null,
                            LoadAssetRestrictionIconCss = false,
                            HasTooltip = false,
                        },
                    };
                }),
            };
        }

        [HttpGet("my/settings/json")]
        public async Task<dynamic> SettingsJsonA()
        {
            var userInfo = await services.users.GetUserById(safeUserSession.userId);
            bool isAdmin = await StaffFilterAttribute.IsStaff(safeUserSession.userId);

            return new
            {
                //TODO: make this actually pull real data
                ChangeUsernameEnabled = true,
                IsAdmin = isAdmin,
                UserId = safeUserSession.userId,
                Name = safeUserSession.username,
                DisplayName = safeUserSession.username,
                IsEmailOnFile = true,
                IsEmailVerified = true,
                IsPhoneFeatureEnabled = true,
                RobuxRemainingForUsernameChange = 0,
                PreviousUserNames = "",
                UseSuperSafePrivacyMode = false,
                IsSuperSafeModeEnabledForPrivacySetting = false,
                UseSuperSafeChat = false,
                IsAppChatSettingEnabled = true,
                IsGameChatSettingEnabled = true,
                IsAccountPrivacySettingsV2Enabled = true,
                IsSetPasswordNotificationEnabled = false,
                ChangePasswordRequiresTwoStepVerification = false,
                ChangeEmailRequiresTwoStepVerification = false,
                UserEmail = "aaa@caelus.lol",
                UserEmailMasked = true,
                UserEmailVerified = true,
                CanHideInventory = true,
                CanTrade = false,
                MissingParentEmail = false,
                IsUpdateEmailSectionShown = true,
                IsUnder13UpdateEmailMessageSectionShown = false,
                IsUserConnectedToFacebook = false,
                IsTwoStepToggleEnabled = false,
                AgeBracket = 0,
                UserAbove13 = true,
                ClientIpAddress = GetRequesterIpRaw(HttpContext),
                AccountAgeInDays = DateTime.UtcNow.Subtract(userInfo.created).Days,
                IsOBC = false,
                IsTBC = false,
                IsAnyBC = false,
                IsPremium = false,
                IsBcRenewalMembership = false,
                BcExpireDate = "/Date(-0)/",
                BcRenewalPeriod = (string?)null,
                BcLevel = (int?)null,
                HasCurrencyOperationError = false,
                CurrencyOperationErrorMessage = (string?)null,
                BlockedUsersModel = new
                {
                    BlockedUserIds = new List<int>() { },
                    BlockedUsers = new List<string>() { },
                    MaxBlockedUsers = 50,
                    Total = 1,
                    Page = 1
                },
                Tab = (string?)null,
                ChangePassword = false,
                IsAccountPinEnabled = true,
                IsAccountRestrictionsFeatureEnabled = true,
                IsAccountRestrictionsSettingEnabled = false,
                IsAccountSettingsSocialNetworksV2Enabled = false,
                IsUiBootstrapModalV2Enabled = true,
                IsI18nBirthdayPickerInAccountSettingsEnabled = true,
                InApp = false,
                MyAccountSecurityModel = new
                {
                    IsEmailSet = true,
                    IsEmailVerified = true,
                    IsTwoStepEnabled = false,
                    ShowSignOutFromAllSessions = true,
                    TwoStepVerificationViewModel = new
                    {
                        UserId = safeUserSession.userId,
                        IsEnabled = false,
                        CodeLength = 6,
                        ValidCodeCharacters = (int?)null
                    }
                },
                ApiProxyDomain = Configuration.BaseUrl,
                AccountSettingsApiDomain = Configuration.BaseUrl,
                AuthDomain = Configuration.BaseUrl,
                IsDisconnectFbSocialSignOnEnabled = true,
                IsDisconnectXboxEnabled = true,
                NotificationSettingsDomain = Configuration.BaseUrl,
                AllowedNotificationSourceTypes = new List<string>
                {
                    "Test",
                    "FriendRequestReceived",
                    "FriendRequestAccepted",
                    "PartyInviteReceived",
                    "PartyMemberJoined",
                    "ChatNewMessage",
                    "PrivateMessageReceived",
                    "UserAddedToPrivateServerWhiteList",
                    "ConversationUniverseChanged",
                    "TeamCreateInvite",
                    "GameUpdate",
                    "DeveloperMetricsAvailable"
                },
                AllowedReceiverDestinationTypes = new List<string>
                {
                    "DesktopPush",
                    "NotificationStream"
                },
                BlacklistedNotificationSourceTypesForMobilePush = new List<string> { },
                MinimumChromeVersionForPushNotifications = 50,
                PushNotificationsEnabledOnFirefox = true,
                LocaleApiDomain = Configuration.BaseUrl,
                HasValidPasswordSet = true,
                IsUpdateEmailApiEndpointEnabled = true,
                FastTrackMember = (string?)null,
                IsFastTrackAccessible = false,
                HasFreeNameChange = false,
                IsAgeDownEnabled = false,
                IsSendVerifyEmailApiEndpointEnabled = true,
                IsPromotionChannelsEndpointEnabled = true,
                ReceiveNewsletter = false,
                SocialNetworksVisibilityPrivacy = 6,
                SocialNetworksVisibilityPrivacyValue = "AllUsers",
                Facebook = (string?)null,
                Twitter = (string?)null,
                YouTube = (string?)null,
                Twitch = (string?)null
            };
        }
    }
}