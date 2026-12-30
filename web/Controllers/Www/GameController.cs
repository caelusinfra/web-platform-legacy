using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Mvc;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Dto.Assets;
using Aisaka.Dto.Games;
using Aisaka.Dto.Users;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models.Assets;
using Aisaka.Models.GameServer;
using static Aisaka.Services.GameInstancesService;
using System.Web;
using Aisaka.Models.Users;
using Aisaka.WebCore.Attributes;
using Aisaka.Services;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/Game")]
    [Host("www.caelus.lol")]
    public class GameController : ControllerBase
    {
        private readonly SecurityNotary _securityNotary;

        public GameController(SecurityNotary securityNotary)
        {
            _securityNotary = securityNotary;
        }

        [HttpPost("PlaceLauncher.ashx")]
        [HttpGet("PlaceLauncher.ashx")]
        public async Task<dynamic> LaunchGame([FromQuery] string request = "RequestGame", long placeId = 0, bool isTeleport = false, string gameId = null)
        {
            if (safeUserSession.userId != 16)
                FeatureFlags.FeatureCheck(FeatureFlag.GamesEnabled, FeatureFlag.GameJoinEnabled);
                
            var user = userSession;
            // soul: This is necessary due to how Roblox handles authentication. 
            // We check for auth; if the user isn't authenticated yet, it means Roblox 
            // hasn't finished the process. We return this stub, and since status 0 
            // signals the client to keep requesting, this should be fine.
            if (user == null)
            {
                return new
                {
                    jobId = (string?)null,
                    status = (int)0,
                    message = "Waiting for server",
                };
            }

            if (!await PassesDiscordLinkGate(user.userId))
            {
                return new
                {
                    jobId = (string?)null,
                    status = (int)JoinStatus.Unauthorized,
                    message = "Please link your Discord account to play games.",
                };
            }

            switch (request)
            {
                case "RequestGame":
                    var result = await services.gameServer.GetServerInstanceForPlace(placeId);
                    if (result.status == JoinStatus.Joining)
                    {
                        var authTicket = services.gameServer.CreateTicket(user.userId, placeId);
                        await Aisaka.Metrics.GameMetrics.ReportGameJoinPlaceLauncherReturned(placeId);
                        return new
                        {
                            jobId = result.job,
                            status = (int)result.status,
                            joinScriptUrl = Configuration.BaseUrl + "/Game/Join.ashx?jobId=" + HttpUtility.UrlEncode(result.job),
                            authenticationUrl = Configuration.BaseUrl + "/Login/Negotiate.ashx",
                            authenticationTicket = authTicket,
                            message = (string?)null,
                        };
                    }
                    return new
                    {
                        jobId = (string?)null,
                        status = (int)result.status,
                        message = "Waiting for server",
                    };
                case "RequestGameJob":
                    // Join a specific game instance
                    if (string.IsNullOrEmpty(gameId))
                    {
                        return new
                        {
                            status = (int)JoinStatus.Error,
                            message = "gameId is required for RequestGameJob"
                        };
                    }
                    var authTicketJob = services.gameServer.CreateTicket(user.userId, placeId);
                    await Aisaka.Metrics.GameMetrics.ReportGameJoinPlaceLauncherReturned(placeId);
                    return new
                    {
                        jobId = gameId,
                        status = (int)JoinStatus.Joining,
                        joinScriptUrl = Configuration.BaseUrl + "/Game/Join.ashx?jobId=" + HttpUtility.UrlEncode(gameId),
                        authenticationUrl = Configuration.BaseUrl + "/Login/Negotiate.ashx",
                        authenticationTicket = authTicketJob,
                        message = (string?)null,
                    };
                default:
                    return new
                    {
                        status = JoinStatus.Error,
                        message = "Invalid request"
                    };
            }
        }

        [HttpGet("join.ashx")]
        public async Task<dynamic> JoinGame([Required, FromQuery] Guid jobId, bool GenerateTeleportJoin = false)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.GamesEnabled, FeatureFlag.GameJoinEnabled);
            GameServerDb serverData = await services.gameServer.GetGameServer(jobId);
            if (serverData == null)
                throw new BadRequestException(1, "Gameserver does not exist");

            var results = await services.users.MultiGetAccountStatus(new List<long> { safeUserSession.userId });
            var entry = results.FirstOrDefault();

            // aexo: i'm sped
            if (entry?.accountStatus != AccountStatus.Ok)
                return new {};

            long placeId = serverData.assetId;
            PlaceEntry placeData = (await services.games.MultiGetPlaceDetails(new[] { placeId })).First();
            long universeId = placeData.universeId;

            long userId = safeUserSession.userId;
            string username = safeUserSession.username;
            string displayName = string.IsNullOrEmpty(safeUserSession.displayName) ? username : safeUserSession.displayName;
            long accountAgeDays = DateTime.Now.Subtract(safeUserSession.created).Days;

            UserMembershipEntry membership = await services.users.GetUserMembership(userId);
            var membershipType = membership != null ? membership.membershipType.ToString() : MembershipType.None.ToString();

            string formattedDateTime = DateTime.Now.ToString("MM/dd/yyyy hh:mm:ss tt");
            string characterAppearanceUrl = $"https://avatar.{Aisaka.Configuration.ReallyBasedUrl}/v1/avatar-fetch?userId={userId}&placeId={placeId}";
            string clientTicket = _securityNotary.GenerateClientTicketV4(userId, username, serverData.id.ToString(), formattedDateTime, accountAgeDays, membershipType, displayName);

            var joinScript = new
            {
                ClientPort = 0,
                MachineAddress = serverData.ip,
                ServerPort = serverData.port,
                PingUrl = "",
                PingInterval = 120,
                UserName = username,
                DisplayName = displayName,
                SeleniumTestMode = false,
                UserId = userId,
                RobloxLocale = "en_us",
                GameLocale = "en_us",
                SuperSafeChat = false,
                CharacterAppearance = characterAppearanceUrl,
                ClientTicket = clientTicket,
                GameId = jobId.ToString(),
                PlaceId = placeData.placeId,
                MeasurementUrl = "",
                WaitingForCharacterGuid = Guid.NewGuid().ToString(),
                BaseUrl = Configuration.BaseUrl,
                ChatStyle = "ClassicAndBubble",
                VendorId = 0,
                ScreenShotInfo = "",
                VideoInfo = "",
                CreatorId = placeData.builderId,
                CreatorTypeEnum = placeData.builderType.ToString(),
                MembershipType = membershipType,
                AccountAge = accountAgeDays,
                CookieStoreFirstTimePlayKey = "rbx_evt_ftp",
                CookieStoreFiveMinutePlayKey = "rbx_evt_fmp",
                CookieStoreEnabled = true,
                IsRobloxPlace = false,
                GenerateTeleportJoin = GenerateTeleportJoin,
                IsUnknownOrUnder13 = false,
                GameChatType = "AllUsers",
                SessionId = $"{Guid.NewGuid().ToString()}|{jobId}|0|www.{Aisaka.Configuration.ReallyBasedUrl}|8|{formattedDateTime}|0|null|{Request.Cookies[".ROBLOSECURITY"]}|null|null|null",
                AnalyticsSessionId = Guid.NewGuid().ToString(),
                DataCenterId = 0,
                UniverseId = universeId,
                BrowserTrackerId = 0,
                UsePortraitMode = false,
                FollowUserId = 0,
                characterAppearanceId = userId,
                CountryCode = "US"
            };

            return _securityNotary.SignScript(JsonConvert.SerializeObject(joinScript, new JsonSerializerSettings
            {
                StringEscapeHandling = StringEscapeHandling.Default
            }));
        }

        [HttpGet("GetCurrentUser.ashx")]
        public async Task<dynamic> GetCurrentUser()
        {
            if (userSession == null)
                return Unauthorized("User is not authorized.");

            return userSession.userId;
        }

        [HttpGet("ClientPresence.ashx"), HttpPost("ClientPresence.ashx")]
        public OkResult ClientPresence()
        {
            return Ok();
        }

        [HttpGet("players/{userId}")]
        public ActionResult<dynamic> ChatWhiteList(long userId)
        {
            return new
            {
                ChatFilter = StaffFilterAttribute.IsOwner(userId) ? "whitelist" : "blacklist",
            };
        }

        [HttpGet("get-join-script")]
        public async Task<dynamic> GetJoinScript(long placeId, string? jobId = null)
        {
            if (safeUserSession.userId != 16)
                FeatureFlags.FeatureCheck(FeatureFlag.GamesEnabled, FeatureFlag.GameJoinEnabled);

            Dto.Assets.MultiGetEntry placeInfo = await services.assets.GetAssetCatalogInfo(placeId);
            if (placeInfo.assetType != Models.Assets.Type.Place) throw new BadRequestException();
            MultiGetAssetDeveloperDetails modInfo = (await services.assets.MultiGetAssetDeveloperDetails(new[] {placeId})).First();
            if (modInfo.moderationStatus != ModerationStatus.ReviewApproved) throw new BadRequestException();

            string ticket = services.gameServer.CreateTicket(safeUserSession.userId, placeId);

            string placeLauncherUrl = jobId != null 
                ? $"{Configuration.BaseUrl}/Game/PlaceLauncher.ashx?request=RequestGameJob&placeId={placeId}&gameId={jobId}"
                : $"{Configuration.BaseUrl}/Game/PlaceLauncher.ashx?request=RequestGame&placeId={placeId}";

            string bootstrapperArgs = $":1+launchmode:play+gameinfo:{ticket}+placelauncherurl:{placeLauncherUrl}+k:l";
            string args = $"RobloxPlayerBeta.exe -a \"{Aisaka.Configuration.BaseUrl}/Login/Negotiate.ashx\" -t \"{ticket}\" -j \"{placeLauncherUrl}\"";

            return new
            {
                prefix = "aisaka-player",
                joinScriptUrl = bootstrapperArgs
            };
        }
    }
}
