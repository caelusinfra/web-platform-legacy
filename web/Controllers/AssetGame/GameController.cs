using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.AssetGame
{
    [ApiController]
    [Route("/Game")]
    [Host("assetgame.caelus.lol")]
    public class GameController : ControllerBase
    {
        [HttpGet("GamePass/GamePassHandler.ashx")]
        public async Task<string> GamePassHandler([FromQuery] string Action, [FromQuery] long UserID, [FromQuery] long PassID)
        {
            if (string.Equals(Action, "HasPass", StringComparison.OrdinalIgnoreCase))
            {
                var has = await services.users.GetUserAssets(UserID, PassID);
                return has.Any() ? "True" : "False";
            }

            throw new NotImplementedException();
        }

        [HttpGet("Tools/ThumbnailAsset.ashx")]
        public async Task<RedirectResult> GetAssetThumbnail([Required, FromQuery(Name = "aid")] long assetId)
        {
            var result = (await services.thumbnails.GetAssetThumbnails(new[] { assetId })).ToList();
            if (result.Count == 0 || result[0].imageUrl == null)
                return new RedirectResult("/img/placeholder.png", false);
            return new RedirectResult(result[0].imageUrl ?? "/img/placeholder.png", false);
        }

        [HttpGet("GetCurrentUser.ashx")]
        public async Task<long> GetCurrentUser()
        {
            if (userSession == null)
                return -1;

            return userSession.userId;
        }

        [HttpGet("ClientPresence.ashx"), HttpPost("ClientPresence.ashx")]
        public OkResult ClientPresence()
        {
            return Ok();
        }

        [HttpPost("report-stats")]
        public OkResult TelemetryFunctions()
        {
            return Ok();
        }

        [HttpGet("validate-machine")]
        [HttpPost("validate-machine")]
        public async Task<dynamic> ValidateMachine()
        {
            var session = userSession;
            if (session != null && Request.HasFormContentType)
            {
                var form = await Request.ReadFormAsync();
                var macs = form.TryGetValue("macAddresses", out var values)
                    ? values.Where(v => !string.IsNullOrEmpty(v)).Select(v => v!).ToList()
                    : new List<string>();
                var ipHash = GetIP();
                _ = Aisaka.Web.Security.AbuseDetection.ProcessAsync(session.userId, ipHash, macs);
            }
            return "true";
        }

        [HttpGet("validate-place-join")]
        public async Task<string> ValidateJoin(long originPlaceId, long destinationPlaceId)
        {
            return "true";
        }
    }
}