using Microsoft.AspNetCore.Mvc;
using Aisaka.Services.Exceptions;

namespace Aisaka.Web.Controllers.Avatar
{
    [ApiController]
    [Route("/v1.1")]
    [Host("avatar.caelus.lol")]
    public class AvatarControllerV1_1 : ControllerBase
    {
        [HttpGet("game-start-info")]
        public async Task<dynamic> GameStartInfo(long universeId)
        {
            var uni = (await services.games.MultiGetUniverseInfo(new[] { universeId })).FirstOrDefault();
            if (uni == null)
                throw new RobloxException(RobloxException.NotFound, 0, "Universe not found");

            return new
            {
                gameAvatarType = uni.universeAvatarType,
                allowCustomAnimations = "True",
                universeAvatarCollisionType = "OuterBox",
                universeAvatarBodyType = "Standard",
                jointPositioningType = "ArtistIntent",
                universeAvatarMinScales = new
                {
                    height = 0.9,
                    width = 0.7,
                    head = 0.95,
                    depth = 0.0,
                    proportion = 0.0,
                    bodyType = 0.0
                },
                universeAvatarMaxScales = new
                {
                    height = 1.05,
                    width = 1.0,
                    head = 1.0,
                    depth = 0.0,
                    proportion = 1.0,
                    bodyType = 1.0
                },
                universeAvatarAssetOverrides = new List<object>()
            };
        }
    }
}