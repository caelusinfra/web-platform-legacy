using Microsoft.AspNetCore.Mvc;
using NetCord.Services;
using Aisaka.Dto.Games;
using Aisaka.Models.Assets;
using Aisaka.Models.GameServer;
using Aisaka.Services.App.FeatureFlags;
using BadRequestException = Aisaka.WebCore.Exceptions.BadRequestException;

namespace Aisaka.Web.Controllers.GameJoin
{
    [ApiController]
    [Route("/v1")]
    [Host("gamejoin.caelus.lol")]
    public class GameJoinControllerV1 : ControllerBase
    {
        [HttpPost("join-game")]
        public async Task<dynamic> JoinGame([FromBody] JoinGameRequest request)
        {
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

            if (user.userId == 16)
            {
                return new
                {
                    jobId = "Test",
                    status = 2,
                    joinScriptUrl = Configuration.BaseUrl + "/Game/Join.ashx?jobId=a52fab09-9371-49ae-b18d-2f1121f5a928",
                    authenticationUrl = Configuration.BaseUrl + "/Login/Negotiate.ashx",
                    authenticationTicket = (string?)null,
                    message = (string?)null
                };
            }

            if (!await PassesDiscordLinkGate(user.userId))
            {
                return new
                {
                    jobId = (string?)null,
                    status = (int)JoinStatus.Unauthorized,
                    // i don't think this even shows but wtv
                    message = "Please link your Discord account to play games.",
                };
            }

            var placeInfo = await services.assets.GetAssetCatalogInfo(request.placeId);
            if (placeInfo.assetType != Models.Assets.Type.Place)
                throw new BadRequestException();
            var modInfo = (await services.assets.MultiGetAssetDeveloperDetails(new[] { request.placeId })).First();
            if (modInfo.moderationStatus != ModerationStatus.ReviewApproved)
                throw new BadRequestException();

            var result = await services.gameServer.GetServerInstanceForPlace(request.placeId);

            if (result.status == JoinStatus.Joining)
            {
                var authTicket = services.gameServer.CreateTicket(user.userId, request.placeId);
     
                return new
                {
                    jobId = result.job,
                    status = (int)result.status,
                    joinScriptUrl = Configuration.BaseUrl + "/Game/Join.ashx?jobId=" + System.Web.HttpUtility.UrlEncode(result.job),
                    authenticationUrl = Configuration.BaseUrl + "/Login/Negotiate.ashx",
                    authenticationTicket = authTicket,
                    message = (string?)null
                };
            }

            return new
            {
                jobId = (string?)null,
                status = (int)result.status,
                message = "Waiting for server",
            };
        }

        [HttpPost("join-game-instance")]
        public async Task<dynamic> JoinGameInstance([FromBody] JoinGameInstanceRequest request)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.GamesEnabled, FeatureFlag.GameJoinEnabled);

            var placeInfo = await services.assets.GetAssetCatalogInfo(request.placeId);
            if (placeInfo.assetType != Models.Assets.Type.Place)
                throw new BadRequestException();
            var modInfo = (await services.assets.MultiGetAssetDeveloperDetails(new[] { request.placeId })).First();
            if (modInfo.moderationStatus != ModerationStatus.ReviewApproved)
                throw new BadRequestException();

            var result = await services.gameServer.GetGameServer(request.gameId);
            if (result == null)
                throw new BadRequestException();

            var authTicket = services.gameServer.CreateTicket(safeUserSession.userId, request.placeId);
            return new
            {
                jobId = result.id,
                status = 2,
                joinScriptUrl = Configuration.BaseUrl + "/Game/Join.ashx?jobId=" + System.Web.HttpUtility.UrlEncode(result.id.ToString()),
                authenticationUrl = Configuration.BaseUrl + "/Login/Negotiate.ashx",
                authenticationTicket = authTicket,
                message = (string?)null
            };
        }
    }
}
