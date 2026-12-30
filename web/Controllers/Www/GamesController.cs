using Microsoft.AspNetCore.Mvc;

namespace Aisaka.Web.Controllers.Www
{
    [ApiController]
    [Route("/games")]
    [Host("www.caelus.lol")]
    public class GamesController : ControllerBase
    {
        [HttpGet("refer")]
        public IActionResult RedirectToGameDetailsPage(long PlaceId)
        {
            return Redirect("/games/" + PlaceId + "/--");
        }

        [HttpGet("getgameinstancesjson")]
        public async Task<dynamic> GetGameServers(long placeId, int startIndex)
        {
            var limit = 10;
            var offset = startIndex;
            var servers = (await services.gameServer.GetGameServers(placeId, offset, limit)).ToList();
            var details = (await services.games.MultiGetPlaceDetails(new []{placeId})).First();
            return new
            {
                PlaceId = placeId,
                ShowShutdownAllButton = false, // todo: enable if user has perms
                Collection = servers.Select(c =>
                {
                    var players = c.players.ToList();
                    return new
                    {
                        Guid = c.id,
                         placeId = placeId,
                        jobId = c.id,
                        Capacity = details.maxPlayerCount,
                        Ping = 100, // todo
                        Fps = 59.95, // todo
                        ShowSlowGameMessage = false, // todo
                        UserCanJoin = true, // todo: false if vip server
                        ShowShutdownButton = false, // todo: true if vip server player owns or user has perms
                        JoinScript = (string?) null, // todo
                        FriendsMouseover = "",
                        FriendsDescription = "",
                        PlayersCapacity = $"{players.Count} of {details.maxPlayerCount}",
                        RobloxAppJoinScript = "", // todo
                        CurrentPlayers = players.Select(c => new
                        {
                            Id = c.userId,
                            Username = c.username,
                            Thumbnail = new
                            {
                                IsFinal = true,
                                Url = "/Thumbs/Avatar-Headshot.ashx?userid=" + c.userId,
                            },
                        }),
                    };
                }),
                TotalCollectionSize = servers.Count,
            };

        }
    }
}